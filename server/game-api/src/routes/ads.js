const Router = require('@koa/router');
const { randomUUID } = require('crypto');
const { addAdItemBundle } = require('../services/progressService');
const { dataStore } = require('../stores');

function createAdsRouter() {
  const router = new Router();

  router.post('/reward/claim', (ctx) => {
    if (!ctx.state.openId) {
      ctx.status = 401;
      ctx.body = { success: false, error: 'Missing OpenID.' };
      return;
    }

    const body = ctx.request.body || {};
    const rewardType = body.rewardType || 'battle_item_bundle';

    const claim = dataStore.recordRewardClaim(ctx.state.openId, {
      id: randomUUID(),
      rewardType,
      placementId: body.placementId || 'unknown',
      createdAt: new Date().toISOString(),
    });

    let save = null;
    if (rewardType === 'battle_item_bundle') {
      save = dataStore.updateSave(
        ctx.state.openId,
        addAdItemBundle(dataStore.getSave(ctx.state.openId)),
      );
    }

    ctx.body = {
      success: true,
      data: {
        claim,
        save,
      },
    };
  });

  return router;
}

module.exports = { createAdsRouter };
