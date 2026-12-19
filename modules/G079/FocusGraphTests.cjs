'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');

const dataPath = path.join(__dirname, 'FocusGraph.json');
const rawText = fs.readFileSync(dataPath, 'utf8');
const data = JSON.parse(rawText);

const namespaceKeyPattern = /^[a-z0-9]+(\.[a-z0-9_]+)+$/;
const validDirections = new Set(['up', 'down', 'left', 'right']);
const validInputModes = new Set(['gamepad', 'keyboard_mouse']);
const requiredTags = [
  'skip_disabled',
  'dialog_restore',
  'boundary',
  'replay',
  'failure',
  'conservation'
];

function validateMetadata(doc) {
  assert.strictEqual(doc.schemaVersion, '1.0.0', 'schemaVersion must be 1.0.0');
  assert.strictEqual(doc.proposalId, 'G079', 'proposalId must be G079');
  assert.strictEqual(doc.status, 'candidate_proposal', 'must remain candidate_proposal');
  assert.strictEqual(doc.integrationTarget, 'none', 'must not integrate into main');
  assert.match(doc.titleKey, namespaceKeyPattern, 'titleKey must use lowercase namespace');
  assert.strictEqual(Number.isInteger(doc.deterministicSeed), true, 'deterministicSeed must be integer');

  const params = doc.parameters;
  assert.strictEqual(typeof params, 'object', 'parameters must be object');
  assert.ok(Number.isInteger(params.maxFocusStackDepth) && params.maxFocusStackDepth > 0);
  assert.ok(Number.isInteger(params.repeatInitialDelayMs) && params.repeatInitialDelayMs > 0);
  assert.ok(Number.isInteger(params.repeatIntervalMs) && params.repeatIntervalMs > 0);
  assert.ok(typeof params.stickDeadzone === 'number' && params.stickDeadzone > 0 && params.stickDeadzone < 1);
  assert.ok(Number.isInteger(params.maxSkipHopsPerInput) && params.maxSkipHopsPerInput > 0);
  assert.strictEqual(typeof params.wrapAroundDefault, 'boolean');
}

function validateSpecsAndAssumptions(doc) {
  assert.ok(Array.isArray(doc.specificationRefs) && doc.specificationRefs.length > 0);
  assert.ok(Array.isArray(doc.candidateAssumptions) && doc.candidateAssumptions.length > 0);

  const specIds = new Set();
  for (const item of doc.specificationRefs) {
    assert.match(item.id, /^spec\.[a-z0-9_.]+$/, `invalid spec id: ${item.id}`);
    assert.strictEqual(specIds.has(item.id), false, `duplicate spec id: ${item.id}`);
    assert.ok(typeof item.source === 'string' && item.source.length > 0);
    assert.ok(typeof item.statement === 'string' && item.statement.length > 0);
    assert.strictEqual(item.pendingApproval, undefined, 'spec refs must stay distinct from assumptions');
    specIds.add(item.id);
  }

  const assumptionIds = new Set();
  for (const item of doc.candidateAssumptions) {
    assert.match(item.id, /^asm\.[a-z0-9_.]+$/, `invalid assumption id: ${item.id}`);
    assert.strictEqual(assumptionIds.has(item.id), false, `duplicate assumption id: ${item.id}`);
    assert.strictEqual(specIds.has(item.id), false, `id collides with spec: ${item.id}`);
    assert.strictEqual(item.pendingApproval, true, `assumption must be pendingApproval: ${item.id}`);
    assert.ok(typeof item.statement === 'string' && item.statement.length > 0);
    assumptionIds.add(item.id);
  }

  return { specIds, assumptionIds };
}

function validateScopes(doc) {
  assert.ok(doc.scopes && typeof doc.scopes === 'object');
  const scopeIds = Object.keys(doc.scopes);
  assert.ok(scopeIds.length >= 2, 'requires base scope and at least one dialog scope');

  const nodeToScope = new Map();
  for (const scopeId of scopeIds) {
    assert.match(scopeId, namespaceKeyPattern, `invalid scope id: ${scopeId}`);
    const scope = doc.scopes[scopeId];
    assert.strictEqual(typeof scope.isModal, 'boolean');
    assert.ok(scope.nodes && typeof scope.nodes === 'object');

    const nodeIds = Object.keys(scope.nodes);
    assert.ok(nodeIds.length > 0, `scope has no nodes: ${scopeId}`);
    assert.ok(nodeIds.includes(scope.defaultFocusId), `invalid defaultFocusId in ${scopeId}`);
    assert.ok(nodeIds.includes(scope.fallbackId), `invalid fallbackId in ${scopeId}`);

    for (const nodeId of nodeIds) {
      assert.match(nodeId, namespaceKeyPattern, `invalid node id: ${nodeId}`);
      assert.strictEqual(nodeToScope.has(nodeId), false, `duplicate node id across scopes: ${nodeId}`);
      nodeToScope.set(nodeId, scopeId);

      const node = scope.nodes[nodeId];
      assert.match(node.labelKey, namespaceKeyPattern, `invalid labelKey on ${nodeId}`);
      assert.ok(node.neighbors && typeof node.neighbors === 'object');
      for (const [dir, targetId] of Object.entries(node.neighbors)) {
        assert.ok(validDirections.has(dir), `invalid direction ${dir} on ${nodeId}`);
        assert.ok(nodeIds.includes(targetId), `neighbor ${targetId} not in scope ${scopeId}`);
        assert.notStrictEqual(targetId, nodeId, `self-loop neighbor on ${nodeId}`);
      }
    }
  }

  return nodeToScope;
}

function validateScenarios(doc, specIds, assumptionIds, nodeToScope) {
  assert.ok(Array.isArray(doc.scenarios) && doc.scenarios.length >= 8, 'at least 8 scenarios required');

  const seenScenarioIds = new Set();
  const coveredTags = new Set();
  const maxDepth = doc.parameters.maxFocusStackDepth;
  const maxHops = doc.parameters.maxSkipHopsPerInput;

  for (const sc of doc.scenarios) {
    assert.match(sc.id, namespaceKeyPattern, `invalid scenario id: ${sc.id}`);
    assert.strictEqual(seenScenarioIds.has(sc.id), false, `duplicate scenario id: ${sc.id}`);
    seenScenarioIds.add(sc.id);

    assert.ok(typeof sc.category === 'string' && sc.category.length > 0);
    assert.ok(Array.isArray(sc.tags) && sc.tags.length > 0);
    for (const tag of sc.tags) {
      coveredTags.add(tag);
    }

    assert.ok(Array.isArray(sc.specRefIds) && sc.specRefIds.length > 0, `${sc.id} needs specRefIds`);
    for (const refId of sc.specRefIds) {
      assert.ok(specIds.has(refId), `${sc.id} references unknown spec ${refId}`);
    }
    assert.ok(Array.isArray(sc.assumptionIds), `${sc.id} needs assumptionIds array`);
    for (const asmId of sc.assumptionIds) {
      assert.ok(assumptionIds.has(asmId), `${sc.id} references unknown assumption ${asmId}`);
    }

    const pre = sc.precondition;
    assert.ok(pre && typeof pre === 'object', `${sc.id} missing precondition`);
    assert.ok(doc.scopes[pre.activeScopeId], `${sc.id} invalid precondition scope`);
    assert.strictEqual(nodeToScope.get(pre.activeFocusId), pre.activeScopeId, `${sc.id} focus/scope mismatch`);
    assert.ok(validInputModes.has(pre.inputMode), `${sc.id} invalid precondition inputMode`);
    assert.ok(Array.isArray(pre.disabledNodeIds));
    for (const disabledId of pre.disabledNodeIds) {
      assert.ok(nodeToScope.has(disabledId), `${sc.id} unknown disabled node ${disabledId}`);
    }
    assert.strictEqual(
      pre.disabledNodeIds.includes(pre.activeFocusId),
      false,
      `${sc.id} precondition activeFocusId cannot start disabled`
    );

    assert.ok(Array.isArray(pre.focusStack) && pre.focusStack.length <= maxDepth);
    for (const frame of pre.focusStack) {
      assert.ok(doc.scopes[frame.scopeId], `${sc.id} invalid stack frame scope`);
      assert.strictEqual(nodeToScope.get(frame.focusId), frame.scopeId, `${sc.id} stack frame mismatch`);
    }

    assert.ok(Array.isArray(sc.steps) && sc.steps.length > 0, `${sc.id} must have steps`);
    const dynamicallyDisabled = new Set(pre.disabledNodeIds);
    for (const step of sc.steps) {
      assert.match(step.action, namespaceKeyPattern, `${sc.id} invalid step action ${step.action}`);
      if (step.scopeId !== undefined) {
        assert.ok(doc.scopes[step.scopeId], `${sc.id} step references unknown scope ${step.scopeId}`);
      }
      if (step.nodeId !== undefined) {
        assert.ok(nodeToScope.has(step.nodeId), `${sc.id} step references unknown node ${step.nodeId}`);
      }
      if (step.action === 'ui.event.node_state_changed' && step.nodeId) {
        if (step.enabled === false) {
          dynamicallyDisabled.add(step.nodeId);
        } else if (step.enabled === true) {
          dynamicallyDisabled.delete(step.nodeId);
        }
      }
    }

    const exp = sc.expected;
    assert.ok(exp && typeof exp === 'object', `${sc.id} missing expected`);
    assert.ok(typeof exp.status === 'string' && exp.status.length > 0);
    assert.ok(doc.scopes[exp.activeScopeId], `${sc.id} invalid expected scope`);
    assert.strictEqual(nodeToScope.get(exp.activeFocusId), exp.activeScopeId, `${sc.id} expected focus/scope mismatch`);
    assert.ok(validInputModes.has(exp.inputMode), `${sc.id} invalid expected inputMode`);
    assert.ok(Number.isInteger(exp.stackDepth) && exp.stackDepth >= 0 && exp.stackDepth <= maxDepth);

    if (exp.skippedIds !== undefined) {
      assert.ok(Array.isArray(exp.skippedIds));
      for (const skippedId of exp.skippedIds) {
        assert.ok(nodeToScope.has(skippedId), `${sc.id} unknown skipped node ${skippedId}`);
        assert.notStrictEqual(skippedId, exp.activeFocusId, `${sc.id} activeFocusId cannot be in skippedIds`);
      }
    }
    if (exp.hopsUsed !== undefined) {
      assert.ok(Number.isInteger(exp.hopsUsed) && exp.hopsUsed > 0 && exp.hopsUsed <= maxHops);
    }
    if (exp.status === 'rejected' || exp.status === 'blocked_no_enabled_target') {
      assert.match(exp.errorCode || '', /^err\.focus\.[a-z0-9_]+$/, `${sc.id} requires err.focus.* errorCode`);
    }

    assert.ok(Array.isArray(sc.invariants) && sc.invariants.length > 0, `${sc.id} must declare invariants`);
    if (sc.invariants.includes('focusTargetEnabled')) {
      assert.strictEqual(
        dynamicallyDisabled.has(exp.activeFocusId),
        false,
        `${sc.id} expected activeFocusId violates focusTargetEnabled`
      );
    }
    if (sc.invariants.includes('worldStateUnchanged')) {
      assert.deepStrictEqual(exp.worldSnapshot, pre.worldSnapshot, `${sc.id} worldSnapshot must be conserved`);
    }
    if (sc.invariants.includes('focusStackBalanced')) {
      assert.strictEqual(exp.stackDepth, pre.focusStack.length, `${sc.id} focusStack must be balanced`);
    }

    if (sc.category === 'replay') {
      assert.ok(sc.replay && typeof sc.replay === 'object', `${sc.id} replay scenario needs replay block`);
      assert.strictEqual(sc.replay.seed, doc.deterministicSeed);
      assert.ok(Number.isInteger(sc.replay.runs) && sc.replay.runs >= 2);
      assert.strictEqual(sc.replay.requireIdenticalTrace, true);
      assert.ok(Array.isArray(sc.replay.expectedFocusTrace));
      assert.strictEqual(sc.replay.expectedFocusTrace.length, sc.steps.length);
      for (const traceNodeId of sc.replay.expectedFocusTrace) {
        assert.ok(nodeToScope.has(traceNodeId), `${sc.id} invalid trace node ${traceNodeId}`);
      }
      assert.strictEqual(
        sc.replay.expectedFocusTrace[sc.replay.expectedFocusTrace.length - 1],
        exp.activeFocusId,
        `${sc.id} final trace entry must match expected.activeFocusId`
      );
    }
  }

  for (const tag of requiredTags) {
    assert.ok(coveredTags.has(tag), `missing required scenario coverage tag: ${tag}`);
  }
}

validateMetadata(data);
const { specIds, assumptionIds } = validateSpecsAndAssumptions(data);
const nodeToScope = validateScopes(data);
validateScenarios(data, specIds, assumptionIds, nodeToScope);

console.log(`FocusGraph acceptance data verified: ${data.scenarios.length} scenarios, ${specIds.size} specs, ${assumptionIds.size} candidate assumptions.`);
