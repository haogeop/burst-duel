const { config } = require('../config');

function openIdMiddleware(ctx, next) {
  const gatewayOpenId = firstHeader(ctx, [
    'X-TT-OPENID',
    'X-TT-OPENID-DY',
    'X-TT-ANONYMOUS-OPENID',
  ]);
  const debugOpenId = config.allowDebugOpenId ? ctx.get('X-Debug-OpenID') : '';

  ctx.state.openId = gatewayOpenId || debugOpenId || null;
  ctx.state.openIdSource = gatewayOpenId ? 'douyin-cloud' : (debugOpenId ? 'debug' : null);

  return next();
}

function firstHeader(ctx, names) {
  for (const name of names) {
    const value = ctx.get(name);
    if (value) return value;
  }

  return '';
}

module.exports = { firstHeader, openIdMiddleware };
