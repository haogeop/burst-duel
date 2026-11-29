const Router = require('@koa/router');
const { dataStore } = require('../stores');

function createUserRouter() {
  const router = new Router();

  router.get('/me', (ctx) => {
    const openId = ctx.state.openId;

    if (!openId) {
      ctx.status = 401;
      ctx.body = {
        success: false,
        error: 'Missing OpenID. Use callContainer in Douyin or X-Debug-OpenID locally.',
      };
      return;
    }

    const user = dataStore.upsertUser(openId);

    ctx.body = {
      success: true,
      data: user,
    };
  });

  return router;
}

module.exports = { createUserRouter };
