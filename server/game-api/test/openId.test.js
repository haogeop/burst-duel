const assert = require('node:assert/strict');
const test = require('node:test');

const { config } = require('../src/config');
const { openIdMiddleware } = require('../src/middleware/openId');

test('openIdMiddleware uses Douyin Cloud gateway OpenID first', async () => {
  const ctx = createContext({
    'x-tt-openid': 'cloud-player',
    'x-debug-openid': 'debug-player',
  });

  await openIdMiddleware(ctx, () => {});

  assert.equal(ctx.state.openId, 'cloud-player');
  assert.equal(ctx.state.openIdSource, 'douyin-cloud');
});

test('openIdMiddleware allows debug OpenID only when enabled', async () => {
  const previous = config.allowDebugOpenId;

  try {
    config.allowDebugOpenId = true;
    const debugCtx = createContext({ 'x-debug-openid': 'local-player' });
    await openIdMiddleware(debugCtx, () => {});
    assert.equal(debugCtx.state.openId, 'local-player');
    assert.equal(debugCtx.state.openIdSource, 'debug');

    config.allowDebugOpenId = false;
    const productionCtx = createContext({ 'x-debug-openid': 'local-player' });
    await openIdMiddleware(productionCtx, () => {});
    assert.equal(productionCtx.state.openId, null);
    assert.equal(productionCtx.state.openIdSource, null);
  } finally {
    config.allowDebugOpenId = previous;
  }
});

function createContext(headers) {
  const normalized = Object.fromEntries(
    Object.entries(headers).map(([key, value]) => [key.toLowerCase(), value]),
  );

  return {
    state: {},
    get(name) {
      return normalized[name.toLowerCase()] || '';
    },
  };
}
