'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');

const KEY_PATTERN = /^[a-z][a-z0-9_]*(\.[a-z0-9_]+)+$/;
const SCENARIO_ID_PATTERN = /^G080-S\d{2}$/;
const ALLOWED_CATEGORIES = new Set(['core', 'boundary', 'failure', 'replay', 'conservation']);
const REQUIRED_CATEGORIES = ['core', 'boundary', 'failure', 'replay', 'conservation'];
const ALLOWED_CAMERAS = new Set(['camera.first_person', 'camera.third_person', 'camera.top_down']);

function loadSpec() {
  const jsonPath = path.join(__dirname, 'PromptSwitch.json');
  const raw = fs.readFileSync(jsonPath, 'utf8');
  return JSON.parse(raw);
}

function assertNamespaceKey(value, label) {
  assert.strictEqual(typeof value, 'string', `${label} must be a string`);
  assert.ok(KEY_PATTERN.test(value), `${label} must use lowercase namespaced key: ${value}`);
}

function testProposalBoundaryAndMetadata(spec) {
  assert.strictEqual(spec.schemaVersion, '1.0.0');
  assert.strictEqual(spec.taskId, 'G080');
  assert.strictEqual(spec.status, 'candidate_proposal');
  assert.strictEqual(spec.integrationStatus, 'isolated_proposal');

  const reqs = spec.specBoundary.existingRequirements;
  const asms = spec.specBoundary.candidateAssumptions;
  assert.ok(Array.isArray(reqs) && reqs.length > 0, 'existingRequirements must be non-empty');
  assert.ok(Array.isArray(asms) && asms.length > 0, 'candidateAssumptions must be non-empty');

  const reqIds = new Set();
  const asmIds = new Set();
  for (const item of reqs) {
    assertNamespaceKey(item.id, 'requirement.id');
    assert.ok(!reqIds.has(item.id), `duplicate requirement id: ${item.id}`);
    reqIds.add(item.id);
  }
  for (const item of asms) {
    assertNamespaceKey(item.id, 'assumption.id');
    assert.ok(!asmIds.has(item.id), `duplicate assumption id: ${item.id}`);
    assert.ok(!reqIds.has(item.id), `requirement and assumption id collision: ${item.id}`);
    asmIds.add(item.id);
  }
  return { reqIds, asmIds };
}

function testParametersAndCatalog(spec) {
  const p = spec.parameters;
  assert.ok(Number.isFinite(p.stickDeadzone) && p.stickDeadzone > 0 && p.stickDeadzone < 1);
  assert.ok(Number.isFinite(p.stickSwitchThreshold) && p.stickSwitchThreshold > p.stickDeadzone && p.stickSwitchThreshold <= 1);
  assert.ok(Number.isInteger(p.stickSustainMs) && p.stickSustainMs > 0);
  assert.ok(Number.isFinite(p.triggerSwitchThreshold) && p.triggerSwitchThreshold > 0 && p.triggerSwitchThreshold <= 1);
  assert.ok(Number.isFinite(p.mouseMoveThresholdPx) && p.mouseMoveThresholdPx > 0);
  assert.ok(Number.isInteger(p.switchCooldownMs) && p.switchCooldownMs > 0);

  const deviceKeys = Object.keys(spec.deviceSchemeMap);
  assert.ok(deviceKeys.includes('device.kbm') && deviceKeys.includes('device.gamepad'));
  for (const dev of deviceKeys) {
    assertNamespaceKey(dev, 'deviceSchemeMap key');
    assertNamespaceKey(spec.deviceSchemeMap[dev], `deviceSchemeMap[${dev}]`);
  }

  const invKeys = Object.keys(spec.invariantsCatalog);
  assert.ok(invKeys.length >= 4, 'invariantsCatalog must define core invariants');
  for (const inv of invKeys) {
    assertNamespaceKey(inv, 'invariantsCatalog key');
  }
  return new Set(invKeys);
}

function testScenarioCoverage(spec) {
  assert.ok(Array.isArray(spec.scenarios) && spec.scenarios.length >= 8, 'must have at least 8 scenarios');
  const seenIds = new Set();
  const seenCategories = new Set();
  let hasDriftProtectionCase = false;

  for (const sc of spec.scenarios) {
    assert.ok(SCENARIO_ID_PATTERN.test(sc.id), `invalid scenario id: ${sc.id}`);
    assert.ok(!seenIds.has(sc.id), `duplicate scenario id: ${sc.id}`);
    seenIds.add(sc.id);
    assert.ok(ALLOWED_CATEGORIES.has(sc.category), `invalid category in ${sc.id}: ${sc.category}`);
    seenCategories.add(sc.category);

    if (
      sc.invariants.includes('inv.no_drift_steal') &&
      sc.preconditions.activeDevice === 'device.kbm' &&
      sc.expected.finalActiveDevice === 'device.kbm' &&
      sc.expected.switchCount === 0
    ) {
      hasDriftProtectionCase = true;
    }
  }

  for (const cat of REQUIRED_CATEGORIES) {
    assert.ok(seenCategories.has(cat), `missing required scenario category: ${cat}`);
  }
  assert.ok(hasDriftProtectionCase, 'must include at least one scenario asserting drift does not steal KBM prompt');
}

function testScenarioConsistency(spec, reqIds, asmIds, invIds) {
  const schemeMap = spec.deviceSchemeMap;
  const cooldownMs = spec.parameters.switchCooldownMs;

  for (const sc of spec.scenarios) {
    assert.ok(Number.isInteger(sc.seed), `${sc.id}: seed must be an integer`);
    assert.ok(Array.isArray(sc.requirementRefs) && sc.requirementRefs.length > 0, `${sc.id}: missing requirementRefs`);
    assert.ok(Array.isArray(sc.assumptionRefs) && sc.assumptionRefs.length > 0, `${sc.id}: missing assumptionRefs`);
    assert.ok(Array.isArray(sc.invariants) && sc.invariants.length > 0, `${sc.id}: missing invariants`);

    for (const r of sc.requirementRefs) assert.ok(reqIds.has(r), `${sc.id}: unknown requirementRef ${r}`);
    for (const a of sc.assumptionRefs) assert.ok(asmIds.has(a), `${sc.id}: unknown assumptionRef ${a}`);
    for (const i of sc.invariants) assert.ok(invIds.has(i), `${sc.id}: unknown invariant ${i}`);

    const pre = sc.preconditions;
    const exp = sc.expected;
    assert.ok(Object.prototype.hasOwnProperty.call(schemeMap, pre.activeDevice), `${sc.id}: unknown preconditions.activeDevice`);
    assert.strictEqual(pre.promptScheme, schemeMap[pre.activeDevice], `${sc.id}: preconditions.promptScheme mismatch`);
    assert.ok(ALLOWED_CAMERAS.has(pre.cameraMode), `${sc.id}: invalid cameraMode ${pre.cameraMode}`);
    assert.ok(Number.isInteger(pre.lastSwitchMs) && pre.lastSwitchMs >= 0, `${sc.id}: invalid lastSwitchMs`);

    assert.ok(Array.isArray(sc.steps) && sc.steps.length > 0, `${sc.id}: steps must be non-empty`);
    for (let idx = 0; idx < sc.steps.length; idx += 1) {
      const step = sc.steps[idx];
      assert.ok(Number.isInteger(step.tMs) && step.tMs >= 0, `${sc.id}: step ${idx} invalid tMs`);
      assertNamespaceKey(step.type, `${sc.id}.steps[${idx}].type`);
      assertNamespaceKey(step.device, `${sc.id}.steps[${idx}].device`);
      if (exp.rejectedSteps.length === 0 && idx > 0) {
        assert.ok(step.tMs >= sc.steps[idx - 1].tMs, `${sc.id}: non-monotonic step timestamp at ${idx}`);
      }
    }

    assert.ok(Object.prototype.hasOwnProperty.call(schemeMap, exp.finalActiveDevice), `${sc.id}: unknown finalActiveDevice`);
    assert.strictEqual(exp.finalPromptScheme, schemeMap[exp.finalActiveDevice], `${sc.id}: finalPromptScheme mismatch`);
    assert.strictEqual(exp.switches.length, exp.switchCount, `${sc.id}: switchCount mismatch`);

    let currentDevice = pre.activeDevice;
    let lastSwitchTime = pre.lastSwitchMs;
    for (const sw of exp.switches) {
      assert.strictEqual(sw.from, currentDevice, `${sc.id}: switch chain broken`);
      assert.notStrictEqual(sw.to, sw.from, `${sc.id}: redundant self-switch`);
      assert.ok(Object.prototype.hasOwnProperty.call(schemeMap, sw.to), `${sc.id}: unknown switch target`);
      assertNamespaceKey(sw.reason, `${sc.id}.switch.reason`);
      if (sw.reason !== 'device.disconnected') {
        assert.ok(sw.tMs - lastSwitchTime >= cooldownMs, `${sc.id}: switch violates cooldown`);
      }
      currentDevice = sw.to;
      lastSwitchTime = sw.tMs;
    }
    assert.strictEqual(currentDevice, exp.finalActiveDevice, `${sc.id}: finalActiveDevice does not match switch chain`);

    for (const rej of exp.rejectedSteps) {
      assert.ok(Number.isInteger(rej.stepIndex) && rej.stepIndex >= 0 && rej.stepIndex < sc.steps.length, `${sc.id}: invalid rejected stepIndex`);
      assertNamespaceKey(rej.errorCode, `${sc.id}.rejectedSteps.errorCode`);
    }

    for (const itemKey of Object.keys(pre.worldSnapshot.inventory)) {
      assertNamespaceKey(itemKey, `${sc.id}.worldSnapshot.inventory key`);
    }
    assert.deepStrictEqual(exp.finalWorldSnapshot, pre.worldSnapshot, `${sc.id}: world state not conserved`);

    if (sc.category === 'replay') {
      assert.ok(Array.isArray(sc.replayRuns) && sc.replayRuns.length >= 2, `${sc.id}: replay scenario needs >= 2 runs`);
      for (const run of sc.replayRuns) {
        assertNamespaceKey(run.runId, `${sc.id}.replayRun.runId`);
        assert.ok(ALLOWED_CAMERAS.has(run.cameraMode), `${sc.id}: invalid replay cameraMode`);
        assert.deepStrictEqual(run.switches, exp.switches, `${sc.id}: replay run ${run.runId} switches diverge`);
        assert.strictEqual(run.finalActiveDevice, exp.finalActiveDevice, `${sc.id}: replay run ${run.runId} final device diverges`);
      }
    }
  }
}

function main() {
  const spec = loadSpec();
  const { reqIds, asmIds } = testProposalBoundaryAndMetadata(spec);
  const invIds = testParametersAndCatalog(spec);
  testScenarioCoverage(spec);
  testScenarioConsistency(spec, reqIds, asmIds, invIds);
  console.log(`PASS G080 PromptSwitch data consistency (${spec.scenarios.length} scenarios verified)`);
}

main();
