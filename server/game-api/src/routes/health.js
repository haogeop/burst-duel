const Router = require('@koa/router');
const { config } = require('../config');

function createHealthRouter() {
  const router = new Router();

  router.get('/health', (ctx) => {
    ctx.body = {
      success: true,
      data: {
        service: config.serviceName,
        status: 'ok',
        time: new Date().toISOString(),
      },
    };
  });

  return router;
}

module.exports = { createHealthRouter };
