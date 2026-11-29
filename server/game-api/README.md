# 游戏后端 API 服务

这是《爆裂高手》首版的游戏后端 API。它是我们自己的 Koa 服务，可以本地运行，也可以后续部署到抖音云。当前覆盖用户、存档、排行榜、配置和广告奖励接口；在线 1v1 的 WebSocket 房间服务后续独立拆分。

## 本地运行

```bash
npm install
npm run dev
```

默认监听：

```text
http://localhost:8090
```

本地默认绑定 `127.0.0.1`。Docker/抖音云中通过 `HOST=0.0.0.0` 暴露服务。

开发期默认使用文件型 store：

```text
STORE_DRIVER=file
DATA_DIR=.local-data
```

数据会写入 `.local-data/burst-duel-store.json`。如果只想做无持久化测试，可以设置：

```bash
STORE_DRIVER=memory npm run dev
```

## 健康检查

```bash
curl http://localhost:8090/api/health
```

## 抖音云部署

如果在 mono repo 中部署，Dockerfile 路径填：

```text
server/game-api/Dockerfile
```

平台访问控制建议保留：

```text
/api/*
```

## 用户身份

线上通过 `callContainer` 调用时，抖音云网关会注入 `X-TT-OPENID`。服务端在 `NODE_ENV=production` 下默认忽略调试身份头。

本地调试可以临时传：

```text
X-Debug-OpenID: local-player-1
```

如需在非生产环境显式开关调试身份，可设置：

```text
ALLOW_DEBUG_OPENID=true
```

## 存档接口

```bash
curl -H 'X-Debug-OpenID: local-player-1' http://localhost:8090/api/save

curl -X POST \
  -H 'Content-Type: application/json' \
  -H 'X-Debug-OpenID: local-player-1' \
  -d '{"upgradeType":"attack"}' \
  http://localhost:8090/api/save/upgrade

curl -X POST \
  -H 'Content-Type: application/json' \
  -H 'X-Debug-OpenID: local-player-1' \
  -d '{"rewardType":"battle_item_bundle","placementId":"prototype-home"}' \
  http://localhost:8090/api/ads/reward/claim
```

当前支持的升级类型：

```text
attack
health
```
