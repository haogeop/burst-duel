const Router = require('@koa/router');
const {
  applyUpgrade,
  normalizeSave,
  stampUpdatedAt,
} = require('../services/progressService');
const { dataStore } = require('../stores');

function createSaveRouter() {
  const router = new Router();

  router.get('/', (ctx) => {
    const openId = requireOpenId(ctx);
    if (!openId) return;

    ctx.body = {
      success: true,
      data: dataStore.getSave(openId),
    };
  });

  router.put('/', (ctx) => {
    const openId = requireOpenId(ctx);
    if (!openId) return;

    const payload = ctx.request.body || {};
    const save = dataStore.updateSave(openId, stampUpdatedAt(normalizeSave(payload)));

    ctx.body = {
      success: true,
      data: save,
    };
  });

  router.post('/upgrade', (ctx) => {
    const openId = requireOpenId(ctx);
    if (!openId) return;

    const payload = ctx.request.body || {};
    const result = applyUpgrade(dataStore.getSave(openId), payload.upgradeType);

    if (!result.ok) {
      ctx.status = result.status;
      ctx.body = {
        success: false,
        error: result.error,
        data: result.data,
      };
      return;
    }

    const save = dataStore.updateSave(openId, result.save);

    ctx.body = {
      success: true,
      data: {
        save,
        cost: result.cost,
      },
    };
  });

  return router;
}

function requireOpenId(ctx) {
  if (ctx.state.openId) return ctx.state.openId;

  ctx.status = 401;
  ctx.body = {
    success: false,
    error: 'Missing OpenID.',
  };
  return null;
}

module.exports = { createSaveRouter };
