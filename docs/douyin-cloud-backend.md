# 抖音云后端说明

## 截图里的仓库地址是什么意思

截图最后的 `https://github.com/bytedance/douyincloud-nodejs-koa-demo/tree/template` 是抖音云提供的 Node.js Koa 模板仓库，不是我们的业务后端必须长期开发的仓库。

推荐用法：

1. 前期可以 fork 或复制官方模板，快速验证部署链路。
2. 正式开发时使用我们自己的仓库或本仓库的 `server/game-api/`。
3. 在抖音云控制台的 Git 部署里授权 GitHub/Gitee/GitLab，选择我们的仓库、分支和 Dockerfile。
4. dev 环境可以 Git 部署或镜像部署；prod 环境按官方文档描述更偏向镜像发布。

## 当前服务访问关系

截图显示外网访问路径类似：

```text
auto_deploy_add /api/*
```

这表示平台已经给服务配置了一个授权访问路径。我们的 Koa 服务也按这个约定暴露 `/api/...`：

```text
GET  /api/health
GET  /api/user/me
GET  /api/save
PUT  /api/save
POST /api/save/upgrade
GET  /api/rankings
POST /api/rankings
POST /api/ads/reward/claim
GET  /api/config
```

小游戏/Unity 侧可以通过抖音云 `callContainer` 调用容器服务。开发调试也可以先用默认域名访问，但线上建议绑定自定义域名。

## 存档与数据库策略

当前采用服务层隔离：

```text
Unity IProgressService
  -> 本地 Mock / 后端 API 实现
  -> game-api
  -> Store Driver
  -> 本地文件数据库 / 抖音云数据库
```

开发阶段：

- Unity Editor 使用 `LocalJsonProgressService`，保存到 `Application.persistentDataPath` 下的 JSON 文件。
- Unity 原型可在 `BattlePrototypeBootstrap` 勾选 `Enable Http Progress Sync`，后台同步到 Koa `/api/save`。
- 本地开发时 `Progress Api Transport` 使用 `UnityWebRequest`，通过 `Progress Api Base Url` 访问 `http://127.0.0.1:8080/api`。
- `game-api` 默认使用 `STORE_DRIVER=file`，保存到 `.local-data/burst-duel-store.json`。
- 本地调试身份使用 `X-Debug-OpenID`。

上线阶段：

- Unity 侧仍使用同一个 `HttpProgressSyncService`，但 `Progress Api Transport` 切到 `DouyinCloudCallContainer`。
- 小游戏先通过 `tt.checkSession` / `tt.login` 保证平台会话，再通过抖音云 `callContainer` 调用 `/api/...`。
- `game-api` 保持接口不变，将 store driver 替换为抖音云数据库实现。

正式版不要依赖 `X-Debug-OpenID`，也不要把调试域名写进发布包。`game-api` 在 `NODE_ENV=production` 下默认忽略 `X-Debug-OpenID`，只信任抖音云网关注入的 OpenID。

资源、升级和广告奖励都应由后端校验。客户端可以展示和发起请求，但不能作为金币、材料、道具发放的最终可信来源。当前 `/api/ads/reward/claim` 已经作为奖励发放入口；正式上线前还需要补充平台广告完成校验或风控校验，避免客户端伪造 claim。

## 服务拆分建议

首版拆成两类服务：

- game-api：登录身份、云端存档、排行榜、配置、广告奖励校验、运营事件。它是我们自己的游戏后端，只是将来部署在抖音云上。
- 独立 WebSocket 服务：在线匹配、房间、回合计时、出手广播、断线重连、战斗结算。

这样做的原因是：普通 API 请求和实时房间服务的生命周期不同。抖音云很适合托管 API；WebSocket 联机服务保持独立，后续可以迁移到更适合长连接和房间状态的环境。

## 平台注入的 OpenID

当小游戏通过抖音云 `callContainer` 调用服务时，平台网关会把用户身份注入到请求头。服务端优先读取：

```text
X-TT-OPENID
```

本地开发时可以用：

```text
X-Debug-OpenID
```

只做本地调试，不要在生产环境依赖调试头。确需在线上临时排查时，也应该通过后端环境变量显式打开 `ALLOW_DEBUG_OPENID=true`，排查结束后关闭。

## 部署准备

1. 把 `server/game-api/` 推到一个后端仓库，或保留在 mono repo 中。
2. 抖音云服务选择 Git 部署时，Dockerfile 填：

```text
server/game-api/Dockerfile
```

3. 服务端监听环境变量 `PORT`，默认 `8080`。
4. 在「服务详情 - 访问控制」中确认 `/api/*` 已授权。
5. 线上访问前绑定自定义域名，并在小游戏后台配置合法 request/socket 域名。
