const app = require('./app');
const { config } = require('./config');

app.listen(config.port, config.host, () => {
  console.log(JSON.stringify({
    level: 'info',
    message: 'Burst Duel API service started',
    host: config.host,
    port: config.port,
    env: config.nodeEnv,
    storeDriver: config.storeDriver,
  }));
});
