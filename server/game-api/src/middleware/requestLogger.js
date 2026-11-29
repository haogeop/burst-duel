async function requestLogger(ctx, next) {
  const startedAt = Date.now();

  await next();

  console.log(JSON.stringify({
    level: 'info',
    method: ctx.method,
    path: ctx.path,
    status: ctx.status,
    durationMs: Date.now() - startedAt,
  }));
}

module.exports = { requestLogger };

