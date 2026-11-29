const Router = require('@koa/router');
const { dataStore } = require('../stores');

function createRankingsRouter() {
  const router = new Router();

  router.get('/', (ctx) => {
    const limit = Math.min(Number(ctx.query.limit || 50), 100);

    ctx.body = {
      success: true,
      data: dataStore.getRankings(limit),
    };
  });

  router.post('/', (ctx) => {
    if (!ctx.state.openId) {
      ctx.status = 401;
      ctx.body = { success: false, error: 'Missing OpenID.' };
      return;
    }

    const body = ctx.request.body || {};
    const score = Number(body.score || 0);

    if (!Number.isFinite(score) || score < 0) {
      ctx.status = 400;
      ctx.body = { success: false, error: 'Invalid score.' };
      return;
    }

    const entry = dataStore.submitScore(ctx.state.openId, {
      score,
      mode: body.mode || 'solo',
      team: Array.isArray(body.team) ? body.team.slice(0, 3) : [],
    });

    ctx.body = {
      success: true,
      data: entry,
    };
  });

  return router;
}

module.exports = { createRankingsRouter };
