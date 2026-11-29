async function errorHandler(ctx, next) {
  try {
    await next();
  } catch (error) {
    const status = error.status || error.statusCode || 500;

    ctx.status = status;
    ctx.body = {
      success: false,
      error: status >= 500 ? 'Internal server error' : error.message,
    };

    console.error(JSON.stringify({
      level: 'error',
      message: error.message,
      status,
      method: ctx.method,
      path: ctx.path,
      stack: error.stack,
    }));
  }
}

module.exports = { errorHandler };

