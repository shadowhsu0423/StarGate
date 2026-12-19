'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');

const DATA_PATH = path.join(__dirname, 'InputBinding.json');
const NAMESPACED_KEY_RE = /^[a-z0-9_]+(\.[a-z0-9_]+)+$/;
const REQUIRED_CATEGORIES = [
  'normal',
  'conflict',
  'boundary',
  'failure',
  'reset_default',
  'replay',
  'conservation'
];

function isNamespacedKey(value) {
  return typeof value === 'string' && NAMESPACED_KEY_RE.test(value);
}

function loadVectorData() {
  const raw = fs.readFileSync(DATA_PATH, 'utf8');
  return JSON.parse(raw);
}

function assertCatalogUnique(items, label) {
  assert.ok(Array.isArray(items) && items.length > 0, `${label} must be a non-empty array`);
  const ids = new Set();
  for (const item of items) {
    assert.ok(item && typeof item.id === 'string' && item.id.length > 0, `${label} item missing id`);
    assert.ok(!ids.has(item.id), `Duplicate id in ${label}: ${item.id}`);
    ids.add(item.id);
  }
  return ids;
}

function assertBindingsInvariants(bindings, profile, config, lockedActions, label) {
  const actionIds = Object.keys(profile.actions);
  const boundActionIds = Object.keys(bindings);
  assert.strictEqual(
    boundActionIds.length,
    actionIds.length,
    `${label}: action count must be conserved`
  );

  const globalTokensByDevice = {};
  const contextTokensByDevice = {};
  for (const device of config.supportedDevices) {
    globalTokensByDevice[device] = new Map();
    contextTokensByDevice[device] = new Map();
  }

  for (const actionId of actionIds) {
    assert.ok(Object.prototype.hasOwnProperty.call(bindings, actionId), `${label}: missing action ${actionId}`);
    const actionMeta = profile.actions[actionId];
    const slotMap = bindings[actionId];
    assert.ok(slotMap && typeof slotMap === 'object', `${label}: invalid slot map for ${actionId}`);
    assert.strictEqual(
      Object.keys(slotMap).length,
      config.supportedDevices.length,
      `${label}: device slot count mismatch for ${actionId}`
    );

    for (const device of config.supportedDevices) {
      const token = slotMap[device];
      if (actionMeta.required) {
        assert.ok(typeof token === 'string' && token.length > 0, `${label}: required action ${actionId} unbound on ${device}`);
      }
      assert.ok(isNamespacedKey(token), `${label}: invalid token format ${token} on ${actionId}/${device}`);
      assert.ok(!config.reservedTokens.includes(token), `${label}: reserved token ${token} bound on ${actionId}/${device}`);

      const allowedPrefixes = config.deviceTokenPrefixes[device];
      assert.ok(
        allowedPrefixes.some((prefix) => token.startsWith(prefix)),
        `${label}: device slot isolation violated for ${actionId}/${device} with ${token}`
      );

      if (actionMeta.context === 'context.global') {
        assert.ok(
          !globalTokensByDevice[device].has(token),
          `${label}: duplicate global token ${token} on ${device}`
        );
        globalTokensByDevice[device].set(token, actionId);
      } else {
        const ctxKey = `${actionMeta.context}|${token}`;
        assert.ok(
          !contextTokensByDevice[device].has(ctxKey),
          `${label}: duplicate token ${token} in ${actionMeta.context} on ${device}`
        );
        contextTokensByDevice[device].set(ctxKey, actionId);
      }
    }
  }

  for (const device of config.supportedDevices) {
    for (const [globalToken, globalAction] of globalTokensByDevice[device].entries()) {
      for (const [ctxKey, otherAction] of contextTokensByDevice[device].entries()) {
        const token = ctxKey.split('|')[1];
        assert.notStrictEqual(
          token,
          globalToken,
          `${label}: ${otherAction} collides with global ${globalAction} on ${device} (${globalToken})`
        );
      }
    }
  }

  for (const lockedId of lockedActions) {
    assert.ok(profile.actions[lockedId] && profile.actions[lockedId].locked, `${label}: ${lockedId} not marked locked`);
    assert.deepStrictEqual(
      bindings[lockedId],
      profile.bindings[lockedId],
      `${label}: locked action ${lockedId} must remain immutable`
    );
  }
}

function runChecks() {
  const data = loadVectorData();

  assert.strictEqual(data.proposalId, 'G078', 'proposalId must be G078');
  assert.strictEqual(data.status, 'candidate_unapproved', 'proposal must stay candidate_unapproved');
  assert.strictEqual(data.integratesToMain, false, 'proposal must not integrate to main');
  assert.ok(Array.isArray(data.dependsOn) && data.dependsOn.includes('D002'), 'dependsOn must include D002');

  const cfg = data.config;
  assert.strictEqual(cfg.schemaVersion, 1, 'schemaVersion must be 1');
  assert.ok(Number.isInteger(cfg.seed), 'seed must be an integer');
  assert.ok(cfg.minSlotsPerAction >= 1 && cfg.maxSlotsPerAction >= cfg.minSlotsPerAction, 'slot bounds invalid');
  assert.ok(cfg.rebindTimeoutSeconds > 0, 'rebindTimeoutSeconds must be positive');
  assert.ok(isNamespacedKey(cfg.conflictPolicy), 'conflictPolicy must be namespaced');

  const reqIds = assertCatalogUnique(data.existingRequirements, 'existingRequirements');
  const asmIds = assertCatalogUnique(data.candidateAssumptions, 'candidateAssumptions');
  for (const id of reqIds) {
    assert.ok(!asmIds.has(id), `Requirement and assumption share id: ${id}`);
  }

  const invIds = assertCatalogUnique(data.invariantCatalog, 'invariantCatalog');
  for (const id of invIds) {
    assert.ok(isNamespacedKey(id), `Invariant id must be namespaced: ${id}`);
  }

  const lockedDefaults = Object.keys(data.defaultProfile.actions).filter(
    (id) => data.defaultProfile.actions[id].locked
  );
  assertBindingsInvariants(data.defaultProfile.bindings, data.defaultProfile, cfg, lockedDefaults, 'defaultProfile');

  assert.ok(Array.isArray(data.scenarios) && data.scenarios.length >= 8, 'At least 8 scenarios required');
  const scenarioIds = new Set();
  const seenCategories = new Set();

  for (const sc of data.scenarios) {
    assert.ok(!scenarioIds.has(sc.id), `Duplicate scenario id: ${sc.id}`);
    scenarioIds.add(sc.id);
    seenCategories.add(sc.category);

    assert.ok(isNamespacedKey(sc.titleKey), `${sc.id}: titleKey must be namespaced`);
    assert.ok(Array.isArray(sc.steps) && sc.steps.length > 0, `${sc.id}: steps must be non-empty`);
    assert.ok(Array.isArray(sc.invariants) && sc.invariants.length > 0, `${sc.id}: invariants must be non-empty`);

    for (const r of sc.requirementRefs) {
      assert.ok(reqIds.has(r), `${sc.id}: unknown requirementRef ${r}`);
    }
    for (const a of sc.assumptionRefs) {
      assert.ok(asmIds.has(a), `${sc.id}: unknown assumptionRef ${a}`);
    }
    for (const inv of sc.invariants) {
      assert.ok(invIds.has(inv), `${sc.id}: unknown invariant ${inv}`);
    }

    assertBindingsInvariants(
      sc.preconditions.bindings,
      data.defaultProfile,
      cfg,
      sc.preconditions.lockedActions,
      `${sc.id}.preconditions`
    );
    assertBindingsInvariants(
      sc.expected.bindings,
      data.defaultProfile,
      cfg,
      sc.preconditions.lockedActions,
      `${sc.id}.expected`
    );

    assert.ok(isNamespacedKey(sc.expected.messageKey), `${sc.id}: messageKey must be namespaced`);
    assert.ok(isNamespacedKey(sc.expected.conflictResolution), `${sc.id}: conflictResolution must be namespaced`);

    if (sc.expected.status === 'rejected') {
      assert.ok(isNamespacedKey(sc.expected.errorCode), `${sc.id}: rejected scenario needs namespaced errorCode`);
      assert.strictEqual(sc.expected.revisionDelta, 0, `${sc.id}: rejected scenario must have revisionDelta 0`);
      assert.deepStrictEqual(
        sc.expected.bindings,
        sc.preconditions.bindings,
        `${sc.id}: rejected scenario must preserve preconditions.bindings`
      );
    } else if (sc.expected.status === 'accepted') {
      assert.strictEqual(sc.expected.errorCode, null, `${sc.id}: accepted scenario must have null errorCode`);
      assert.ok(
        Number.isInteger(sc.expected.revisionDelta) && sc.expected.revisionDelta >= 0,
        `${sc.id}: accepted scenario needs non-negative integer revisionDelta`
      );
    } else {
      assert.fail(`${sc.id}: unexpected status ${sc.expected.status}`);
    }

    if (sc.invariants.includes('inv.default_profile_immutable')) {
      assert.deepStrictEqual(
        sc.expected.bindings,
        data.defaultProfile.bindings,
        `${sc.id}: full reset must match defaultProfile.bindings`
      );
      assert.strictEqual(sc.expected.dirty, false, `${sc.id}: full reset must clear dirty flag`);
    }

    if (sc.invariants.includes('inv.deterministic_replay')) {
      assert.ok(Number.isInteger(sc.replayRuns) && sc.replayRuns >= 2, `${sc.id}: replayRuns must be >= 2`);
      assert.ok(
        Array.isArray(sc.expected.replaySnapshots) && sc.expected.replaySnapshots.length === sc.replayRuns,
        `${sc.id}: replaySnapshots length must match replayRuns`
      );
      for (const snap of sc.expected.replaySnapshots) {
        assert.deepStrictEqual(snap, sc.expected.bindings, `${sc.id}: replay snapshot mismatch`);
      }
    }
  }

  for (const cat of REQUIRED_CATEGORIES) {
    assert.ok(seenCategories.has(cat), `Missing required scenario category: ${cat}`);
  }

  console.log(`PASS: G078 InputBinding black-box vector consistency verified (${data.scenarios.length} scenarios).`);
}

runChecks();
