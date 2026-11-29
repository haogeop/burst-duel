const assert = require('node:assert/strict');
const test = require('node:test');

const {
  addAdItemBundle,
  applyUpgrade,
  createDefaultSave,
  normalizeProgress,
} = require('../src/services/progressService');

test('normalizeProgress clamps invalid values to safe prototype defaults', () => {
  const progress = normalizeProgress({
    coins: -10,
    materials: 'bad',
    attackLevel: 0,
    currentStage: 0,
    bestStage: 2,
    stageAttempts: -4,
    healthLevel: 3.9,
    healPillCount: -1,
  });

  assert.equal(progress.coins, 0);
  assert.equal(progress.materials, 4);
  assert.equal(progress.currentStage, 1);
  assert.equal(progress.bestStage, 2);
  assert.equal(progress.stageAttempts, 0);
  assert.equal(progress.attackLevel, 1);
  assert.equal(progress.healthLevel, 3);
  assert.equal(progress.healPillCount, 0);

  const nullProgress = normalizeProgress(null);
  assert.equal(nullProgress.coins, 120);
  assert.equal(nullProgress.currentStage, 1);
  assert.equal(nullProgress.attackLevel, 1);
  assert.equal(nullProgress.healthLevel, 1);
});

test('applyUpgrade spends resources and increases requested level', () => {
  const save = createDefaultSave();
  const result = applyUpgrade(save, 'attack');

  assert.equal(result.ok, true);
  assert.equal(result.save.progress.attackLevel, 2);
  assert.equal(result.save.progress.coins, 60);
  assert.equal(result.save.progress.materials, 3);
  assert.deepEqual(result.cost, { coins: 60, materials: 1 });
});

test('applyUpgrade supports health as the second permanent upgrade line', () => {
  const save = createDefaultSave();
  const result = applyUpgrade(save, 'health');

  assert.equal(result.ok, true);
  assert.equal(result.save.progress.healthLevel, 2);
  assert.equal(result.save.progress.attackLevel, 1);
  assert.equal(result.save.progress.coins, 65);
  assert.equal(result.save.progress.materials, 3);
  assert.deepEqual(result.cost, { coins: 55, materials: 1 });
});

test('applyUpgrade rejects invalid upgrade types and insufficient resources', () => {
  const invalid = applyUpgrade(createDefaultSave(), 'unknown');
  assert.equal(invalid.ok, false);
  assert.equal(invalid.status, 400);

  const poorSave = createDefaultSave();
  poorSave.progress.coins = 0;
  const insufficient = applyUpgrade(poorSave, 'health');
  assert.equal(insufficient.ok, false);
  assert.equal(insufficient.error, 'Not enough resources.');
});

test('addAdItemBundle increases one-use item inventory', () => {
  const save = addAdItemBundle(createDefaultSave());

  assert.equal(save.progress.healPillCount, 2);
  assert.equal(save.progress.powerArrowCount, 2);
  assert.equal(save.progress.guardCharmCount, 2);
  assert.ok(save.updatedAt);
});
