const DEFAULT_PROGRESS = Object.freeze({
  coins: 120,
  materials: 4,
  currentStage: 1,
  bestStage: 1,
  stageAttempts: 0,
  attackLevel: 1,
  healthLevel: 1,
  healPillCount: 1,
  powerArrowCount: 1,
  guardCharmCount: 1,
});

const UPGRADE_CONFIGS = Object.freeze({
  attack: Object.freeze({
    levelKey: 'attackLevel',
    baseCoins: 60,
    coinsPerLevel: 35,
    baseMaterials: 1,
    materialsPerLevel: 1,
  }),
  health: Object.freeze({
    levelKey: 'healthLevel',
    baseCoins: 55,
    coinsPerLevel: 32,
    baseMaterials: 1,
    materialsPerLevel: 1,
  }),
});

function createDefaultSave() {
  return {
    version: 1,
    progress: normalizeProgress(),
    updatedAt: null,
  };
}

function normalizeSave(save) {
  const source = save && typeof save === 'object' ? save : {};

  return {
    version: clampInt(source.version, 1, 1),
    progress: normalizeProgress(source.progress),
    updatedAt: typeof source.updatedAt === 'string' ? source.updatedAt : null,
  };
}

function normalizeProgress(progress = {}) {
  const source = progress && typeof progress === 'object' ? progress : {};
  const currentStage = clampInt(source.currentStage, DEFAULT_PROGRESS.currentStage, 1);
  const bestStage = Math.max(currentStage, clampInt(source.bestStage, DEFAULT_PROGRESS.bestStage, 1));

  return {
    coins: clampInt(source.coins, DEFAULT_PROGRESS.coins, 0),
    materials: clampInt(source.materials, DEFAULT_PROGRESS.materials, 0),
    currentStage,
    bestStage,
    stageAttempts: clampInt(source.stageAttempts, DEFAULT_PROGRESS.stageAttempts, 0),
    attackLevel: clampInt(source.attackLevel, DEFAULT_PROGRESS.attackLevel, 1),
    healthLevel: clampInt(source.healthLevel, DEFAULT_PROGRESS.healthLevel, 1),
    healPillCount: clampInt(source.healPillCount, DEFAULT_PROGRESS.healPillCount, 0),
    powerArrowCount: clampInt(source.powerArrowCount, DEFAULT_PROGRESS.powerArrowCount, 0),
    guardCharmCount: clampInt(source.guardCharmCount, DEFAULT_PROGRESS.guardCharmCount, 0),
  };
}

function applyUpgrade(save, upgradeType) {
  const upgradeConfig = UPGRADE_CONFIGS[upgradeType];
  if (!upgradeConfig) {
    return {
      ok: false,
      status: 400,
      error: 'Invalid upgrade type.',
    };
  }

  const normalizedSave = normalizeSave(save);
  const progress = normalizedSave.progress;
  const currentLevel = progress[upgradeConfig.levelKey];
  const cost = getUpgradeCost(upgradeType, currentLevel);

  if (progress.coins < cost.coins || progress.materials < cost.materials) {
    return {
      ok: false,
      status: 400,
      error: 'Not enough resources.',
      data: {
        progress,
        cost,
      },
    };
  }

  progress.coins -= cost.coins;
  progress.materials -= cost.materials;
  progress[upgradeConfig.levelKey] += 1;

  return {
    ok: true,
    save: stampUpdatedAt(normalizedSave),
    cost,
  };
}

function addAdItemBundle(save) {
  const normalizedSave = normalizeSave(save);

  normalizedSave.progress.healPillCount += 1;
  normalizedSave.progress.powerArrowCount += 1;
  normalizedSave.progress.guardCharmCount += 1;

  return stampUpdatedAt(normalizedSave);
}

function getUpgradeCost(upgradeType, currentLevel) {
  const upgradeConfig = UPGRADE_CONFIGS[upgradeType];
  if (!upgradeConfig) return null;

  const safeLevel = clampInt(currentLevel, 1, 1);

  return {
    coins: upgradeConfig.baseCoins + (safeLevel - 1) * upgradeConfig.coinsPerLevel,
    materials: upgradeConfig.baseMaterials + (safeLevel - 1) * upgradeConfig.materialsPerLevel,
  };
}

function stampUpdatedAt(save) {
  return {
    ...normalizeSave(save),
    updatedAt: new Date().toISOString(),
  };
}

function clampInt(value, fallback, min) {
  const numberValue = Number(value);
  if (!Number.isFinite(numberValue)) return fallback;
  return Math.max(min, Math.floor(numberValue));
}

module.exports = {
  DEFAULT_PROGRESS,
  UPGRADE_CONFIGS,
  addAdItemBundle,
  applyUpgrade,
  createDefaultSave,
  getUpgradeCost,
  normalizeProgress,
  normalizeSave,
  stampUpdatedAt,
};
