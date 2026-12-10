# 爆裂高手

中国风回合制抛物线射击小游戏。当前技术路线：Unity 客户端 + 抖音小游戏发布 + 抖音云 API 服务 + 独立 WebSocket 联机服务。

## 当前工作区

```text
.
├── Assets/                      # Unity 主客户端资源与 C# 玩法代码
│   ├── Scenes/BattlePrototype.unity
│   └── Icon/burst-duel-icon-1024.png
├── Packages/                    # Unity 包配置
├── ProjectSettings/             # Unity 工程设置
├── cloudfunctions/              # 抖音云函数模板示例
├── docs/                        # 平台、后端、Unity 开发说明
├── game.js                      # 抖音小游戏模板入口，临时原生 Canvas 壳
├── game.json                    # 抖音小游戏横屏配置
├── project.config.json          # 抖音开发者工具项目配置
├── server/game-api/             # 我们自己的游戏后端 API，可部署到抖音云
└── java-springboot-demo/         # 抖音云 Spring Boot 模板示例
```

`burst-duel` 仓库根目录就是 Unity 工程根目录。用 Unity Hub 直接打开本目录即可。主游戏代码放在 `Assets/Scripts/`。

当前根目录保留的 `game.js` 是抖音开发者工具模板入口，只用于平台壳和快速预览；正式客户端以 Unity 工程为准，后续 Unity 导出抖音小游戏时会替换这部分产物。

## 第一阶段目标

- Unity 工程初始化与小游戏导出链路验证
- 横屏基础战斗场景：`Assets/Scenes/BattlePrototype.unity`
- 一个角色、一个敌人、一个投射物
- 拖拽瞄准、力度控制、轨迹预览
- 投射物飞行、命中检测、伤害、血条、镜头切换与胜负结算
- 抖音云 API 服务最小可用：健康检查、用户、存档、排行榜、广告奖励占位

## 当前原型

用 Unity Hub 打开本目录后，打开 `Assets/Scenes/BattlePrototype.unity`，点击 Play 即可测试。

操作方式：按住鼠标左键或触摸屏幕拖拽蓄力，松开发射。HUD 会分别显示角度、力度和当前角色实际投射速度。命中头部伤害最高，身体正常，腿部较低。

当前双方距离被拉开到单屏无法完整看见。每个回合开始时，镜头会移回当前出手角色一侧；投射物飞行时镜头会短暂跟随，但未命中时最多追到对方一侧，不会继续追出战场。敌人 AI 会随机命中或打偏，不再固定百分百命中。一局结束后会显示胜负结算，胜利可继续下一关，失败可重试当前关。

当前首版规则按单角色设计，不做 3 人选角和车轮战。原型已加入 `BattlePrototypeConfig`，用于配置单角色、敌人、投射物、AI、道具、帮手、技能、奖励和平台服务。主页左侧展示角色形象，右侧提供铜钱/材料、攻击等级和生命等级升级入口。投射速度保留为角色/武器特性，不作为升级项；道具作为一次性库存，不做强化等级。局内已有回血丹、强力箭、护身符 3 个一次性道具，可通过激励视频广告发放库存。纸人帮手会显示在角色旁边，进入就绪状态后需要玩家手动拖拽瞄准发射，不会自动命中。角色已加入轻量怒气技能“爆裂箭”，满怒后点击技能按钮，再拖拽瞄准发射。

当前已加入第一版单机 PvE 闯关推进：玩家胜利后进入下一关，失败停留当前关；敌人会随关数逐步提高血量、攻击力、AI 命中率和投射速度；第 5、10、15、20 关有不同名字、颜色、武器和技能参数的阶段 Boss。第 3 关起会逐步切换关卡风场，实际投射物、弹道预览和 AI 使用同一套风力计算；轨迹预览遇到连续坡面时会提前截断到真实落点，避免显示穿过地面的假路径。同时加入空中子弹扩散区域，投射物真正穿过带 `x2`、`x3` 或 `x5` 标识的竖装矩形后，会扩散成对应数量的同伤害子弹，不改变单发伤害。区域每局随机横向/纵向位置，并随机选择固定或左右移动，让玩家在多发攻击和稳定命中之间做选择。已加入第一版随机连续坡地：每局独立生成一套平滑起伏的连续地面，玩家、敌人和帮手会自动落在坡面高度上，地形种子与关数及 Boss 阶段无关；坡顶已经接入 `EdgeCollider2D`，并增加连续地面扫掠检测，投射物高速跨过坡面时也会被截停、贴到坡面法线外侧并触发撞地效果，不会穿透地面。撞地会生成真实尘土粒子、火花粒子和扩散动画，命中会根据普通命中、爆头和护盾触发不同颜色的粒子/闪光，并带短促镜头震动；扩散区域触发也有独立的粒子爆发。命中后的受击使用 Unity 2D 物理：头部默认击飞、身体默认击倒、腿部默认轻度踉跄；投掷物还可独立配置冲击力、抬升、旋转、恢复时间和是否允许击飞。当前不加入额外的阻挡型障碍。主页会显示当前关、对手、武器、技能和地貌，结算奖励会随关卡提升，Boss 关额外给材料。具体设计见 [游戏设计备忘录](docs/game-design-notes.md)。

当前 Unity 原型已接入本地存档服务、远程存档同步和激励视频广告服务层。升级、战斗奖励、激励视频奖励和一次性道具消耗会保存到本机 JSON；也可以在 `BattlePrototypeBootstrap` 上开启远程同步，本地开发走普通 HTTP，抖音小游戏包走 `tt.login` + 抖音云 `callContainer` 调用 `/api/save`。广告按钮会先走 `IRewardedAdService`，Editor 下用 Mock，抖音 WebGL 环境下走 `TTSDK.TT.CreateRewardedVideoAd`，完播后再调用后端 `/api/ads/reward/claim` 发放道具。

开发测试时，主页右下角会在 Unity Editor 或 Development Build 中显示“测试跳关”入口。输入关卡号并点击“跳转”即可直接切换当前关卡，刷新对手、风场、扩散区和随机坡地预览；点击开始战斗时会重新抽取本局地形；该入口不会出现在正式发布包中。

后端 Koa 服务已提供开发期文件型数据仓库：

```text
GET  /api/save
PUT  /api/save
POST /api/save/upgrade
POST /api/ads/reward/claim
```

本地默认写入 `server/game-api/.local-data/`，该目录不会提交。部署到抖音云后，保持 API 不变，替换后端 store driver 为抖音云数据库实现。推荐抖音云服务名使用 `burst-duel-game-api`。

游戏 icon 已使用用户提供的卡通弓箭图：

- Unity 原始资产：`Assets/Icon/burst-duel-icon-1024.png`
- 抖音资料页规格：`icon.png`，600x600

## 关键文档

- [抖音云后端说明](docs/douyin-cloud-backend.md)
- [必接能力清单](docs/essential-skills-checklist.md)
- [Unity 小游戏开发规范](docs/unity-mini-game-plan.md)
- [开源 Unity 复用调研](docs/open-source-unity-reuse-audit.md)

## 备份与恢复

仓库保存 Unity 工程、后端、美术、设计文档，以及从工程外补充归档的图片、截图和开发记录。历史导出包与六份参考项目源码快照保存在 [工作区备份 Release](https://github.com/haogeop/burst-duel/releases/tag/workspace-backup-2026-12-10)。恢复方法、文件位置和校验说明见 [本地工作区备份与恢复](docs/workspace-backup.md)。
