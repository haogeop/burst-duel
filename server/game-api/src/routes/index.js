const Router = require('@koa/router');

const { createAdsRouter } = require('./ads');
const { createConfigRouter } = require('./config');
const { createHealthRouter } = require('./health');
const { createRankingsRouter } = require('./rankings');
const { createSaveRouter } = require('./save');
const { createUserRouter } = require('./user');

function createApiRouter() {
  const router = new Router();

  router.use(createHealthRouter().routes());
  router.use('/ads', createAdsRouter().routes());
  router.use('/config', createConfigRouter().routes());
  router.use('/rankings', createRankingsRouter().routes());
  router.use('/save', createSaveRouter().routes());
  router.use('/user', createUserRouter().routes());

  return router;
}

module.exports = { createApiRouter };

