const Koa = require('koa');
const Router = require('@koa/router');
const bodyParser = require('koa-bodyparser');

const { errorHandler } = require('./middleware/errorHandler');
const { openIdMiddleware } = require('./middleware/openId');
const { requestLogger } = require('./middleware/requestLogger');
const { createApiRouter } = require('./routes');

const app = new Koa();
const rootRouter = new Router();
const apiRouter = createApiRouter();

app.use(errorHandler);
app.use(requestLogger);
app.use(openIdMiddleware);
app.use(bodyParser({
  enableTypes: ['json'],
  jsonLimit: '1mb',
}));

rootRouter.get('/health', (ctx) => {
  ctx.body = { ok: true };
});

rootRouter.use('/api', apiRouter.routes(), apiRouter.allowedMethods());

app.use(rootRouter.routes());
app.use(rootRouter.allowedMethods());

module.exports = app;
