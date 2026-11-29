const users = new Map();
const saves = new Map();
const rankings = new Map();
const rewardClaims = new Map();

const { createDefaultSave, normalizeSave } = require('../services/progressService');

const memoryStore = {
  upsertUser(openId) {
    if (!users.has(openId)) {
      users.set(openId, {
        openId,
        createdAt: new Date().toISOString(),
      });
    }

    return users.get(openId);
  },

  getSave(openId) {
    return clone(saves.get(openId) || createDefaultSave());
  },

  updateSave(openId, save) {
    const nextSave = normalizeSave(save);

    saves.set(openId, nextSave);
    return clone(nextSave);
  },

  submitScore(openId, data) {
    const previous = rankings.get(openId);
    const entry = {
      openId,
      score: data.score,
      mode: data.mode,
      team: data.team,
      updatedAt: new Date().toISOString(),
    };

    if (!previous || data.score >= previous.score) {
      rankings.set(openId, entry);
      return clone(entry);
    }

    return clone(previous);
  },

  getRankings(limit) {
    return Array.from(rankings.values())
      .sort((a, b) => b.score - a.score)
      .slice(0, limit)
      .map(clone);
  },

  recordRewardClaim(openId, claim) {
    const claims = rewardClaims.get(openId) || [];
    claims.push(claim);
    rewardClaims.set(openId, claims);
    return clone(claim);
  },
};

function clone(value) {
  return JSON.parse(JSON.stringify(value));
}

module.exports = { memoryStore };
