const { config } = require('../config');
const { createFileStore } = require('./fileStore');
const { memoryStore } = require('./memoryStore');

const dataStore = config.storeDriver === 'memory'
  ? memoryStore
  : createFileStore({ dataDir: config.dataDir });

module.exports = { dataStore };
