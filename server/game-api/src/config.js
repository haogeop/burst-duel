const config = {
  nodeEnv: process.env.NODE_ENV || 'development',
  host: process.env.HOST || '127.0.0.1',
  port: Number(process.env.PORT || 8090),
  serviceName: process.env.SERVICE_NAME || 'burst-duel-game-api',
  storeDriver: process.env.STORE_DRIVER || 'file',
  dataDir: process.env.DATA_DIR || '.local-data',
  allowDebugOpenId: process.env.ALLOW_DEBUG_OPENID === 'true'
    || process.env.NODE_ENV !== 'production',
};

module.exports = { config };
