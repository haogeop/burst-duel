const fs = require('fs');
const path = require('path');

const { createDefaultSave, normalizeSave } = require('../services/progressService');

const EMPTY_STATE = Object.freeze({
  users: {},
  saves: {},
  rankings: {},
  rewardClaims: {},
});

function createFileStore(options = {}) {
  const dataDir = options.dataDir || path.join(process.cwd(), '.local-data');
  const filePath = options.filePath || path.join(dataDir, 'burst-duel-store.json');
  let state = loadState(filePath);

  return {
    upsertUser(openId) {
      if (!state.users[openId]) {
        state.users[openId] = {
          openId,
          createdAt: new Date().toISOString(),
        };
        persistState(filePath, state);
      }

      return clone(state.users[openId]);
    },

    getSave(openId) {
      return clone(state.saves[openId] || createDefaultSave());
    },

    updateSave(openId, save) {
      const nextSave = normalizeSave(save);
      state.saves[openId] = nextSave;
      persistState(filePath, state);
      return clone(nextSave);
    },

    submitScore(openId, data) {
      const previous = state.rankings[openId];
      const entry = {
        openId,
        score: data.score,
        mode: data.mode,
        team: data.team,
        updatedAt: new Date().toISOString(),
      };

      if (!previous || data.score >= previous.score) {
        state.rankings[openId] = entry;
        persistState(filePath, state);
        return clone(entry);
      }

      return clone(previous);
    },

    getRankings(limit) {
      return Object.values(state.rankings)
        .sort((a, b) => b.score - a.score)
        .slice(0, limit)
        .map(clone);
    },

    recordRewardClaim(openId, claim) {
      const claims = state.rewardClaims[openId] || [];
      claims.push(claim);
      state.rewardClaims[openId] = claims;
      persistState(filePath, state);
      return clone(claim);
    },
  };
}

function loadState(filePath) {
  if (!fs.existsSync(filePath)) {
    return clone(EMPTY_STATE);
  }

  try {
    const parsed = JSON.parse(fs.readFileSync(filePath, 'utf8'));
    return {
      users: normalizeRecord(parsed.users),
      saves: normalizeSaves(parsed.saves),
      rankings: normalizeRecord(parsed.rankings),
      rewardClaims: normalizeRecord(parsed.rewardClaims),
    };
  } catch (error) {
    console.warn(`Failed to read local data store, starting fresh: ${error.message}`);
    return clone(EMPTY_STATE);
  }
}

function persistState(filePath, state) {
  fs.mkdirSync(path.dirname(filePath), { recursive: true });

  const tempPath = `${filePath}.tmp`;
  fs.writeFileSync(tempPath, JSON.stringify(state, null, 2));
  fs.renameSync(tempPath, filePath);
}

function normalizeRecord(value) {
  return value && typeof value === 'object' && !Array.isArray(value) ? value : {};
}

function normalizeSaves(value) {
  const rawSaves = normalizeRecord(value);
  const saves = {};

  for (const [openId, save] of Object.entries(rawSaves)) {
    saves[openId] = normalizeSave(save);
  }

  return saves;
}

function clone(value) {
  return JSON.parse(JSON.stringify(value));
}

module.exports = { createFileStore };
