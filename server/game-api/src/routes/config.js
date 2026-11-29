const Router = require('@koa/router');

function createConfigRouter() {
  const router = new Router();

  router.get('/', (ctx) => {
    ctx.body = {
      success: true,
      data: {
        gameVersion: '0.1.0',
        featureFlags: {
          onlineMatchmaking: false,
          rewardedAds: true,
          sidebarRevisit: true,
          inAppPurchase: false,
        },
        prototypeCharacters: [
          'swordsman',
          'female-general',
          'mechanist',
          'daoist',
          'crossbowman',
          'lion-dance-boy',
        ],
      },
    };
  });

  return router;
}

module.exports = { createConfigRouter };

