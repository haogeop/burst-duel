# BurstDuel Unity Prototype

仓库根目录就是 Unity 原型工程。当前已检测到 Unity Editor `6000.3.25f1`，并已建立可直接运行的第一版战斗原型场景。

## 使用方式

1. 用 Unity Hub 打开 `burst-duel/` 仓库根目录。
2. 打开 `Assets/Scenes/BattlePrototype.unity`。
3. 点击 Play。
4. 先在主页查看角色、升级入口和一次性道具库存，点击“开始战斗”。
5. 战斗中按住鼠标左键或触摸屏幕拖拽蓄力，松开发射。

场景里只有一个 `BattlePrototypeBootstrap`。运行后它会创建摄像机、山水背景、双方角色、命中区域、轨迹线、投射物模板、HUD 和回合控制器。

当前 `BattlePrototype.unity` 是临时原型场景。正式结构已确定为 `HomeScene + BattleScene`：主页负责角色展示、升级、道具和广告奖励，战斗场景负责回合战斗，并在场景内按章节加载地图 prefab。首版不会一关一个 Unity Scene，预计每 10 关左右切换一套地图 prefab。

当前原型支持：

- 拖拽同时调整角度和力度。
- HUD 分别显示角度、力度、实际投射速度。
- 单角色、敌人、投射物、AI、道具、帮手和奖励已通过 `BattlePrototypeConfig` 做原型配置。
- 不同角色/武器可配置不同投射速度倍率，该数值作为手感特性，不进入首版升级线。
- 关卡可配置风场，实际投射物、弹道预览和 AI 使用同一套风力计算；弹道预览遇到连续坡面会截断到真实落点，HUD 会显示当前风场名称和强度。
- 关卡可配置多种视觉地形主题，并有第一版随机连续坡地：每局生成一套平滑起伏的连续地面，角色和帮手出生点自动落在坡面高度上；坡顶使用 `EdgeCollider2D`，投射物可以检测撞地；地形随机种子与关数无关，当前不添加额外的阻挡型障碍。
- 关卡可配置空中子弹扩散区域，当前支持 `x2`、`x3`、`x5`；区域显示为带扩散数量标识的竖装矩形框，每局随机位置并随机固定或左右移动，投射物穿过后扩散成对应数量的同伤害子弹，不创建阻挡弹道的碰撞体。
- 主页左半部分展示当前角色形象，右半部分提供铜钱/材料、攻击等级、生命等级升级入口。
- 已有 3 个一次性局内道具：回血丹、强力箭、护身符，当前可用“看广告领道具”补充库存。
- 已有 1 个轻量帮手：纸人显示在角色旁边，每隔若干玩家回合进入就绪状态后，由玩家手动拖拽瞄准发射弱攻击。
- 已有 1 个轻量怒气技能：爆裂箭。回合开始、命中和受击会积累怒气，满怒后点击技能按钮，再拖拽瞄准发射。
- 已有本地 JSON 存档服务：升级、战斗奖励、激励视频奖励、道具消耗都会保存到本机，重开 Play 后继续读取。
- Unity Editor 或 Development Build 的主页右下角提供“测试跳关”入口，可输入目标关卡并直接刷新当前关卡配置；正式发布包不显示这个入口。
- `BattlePrototypeBootstrap` 提供 `Enable Http Progress Sync` 开关。开启后会继续本地优先，并按 `Progress Api Transport` 选择远程同步方式。
- 本地开发时 `Progress Api Transport = UnityWebRequest`，使用 `Progress Api Base Url` 和 `Progress Debug Open Id` 访问本地 `game-api`。
- 抖音小游戏包里 `Progress Api Transport = DouyinCloudCallContainer`，填写 `Douyin Cloud Env Id`、`Douyin Cloud Service Id` 和 `Progress Api Path Prefix=/api`，客户端会先检查/发起抖音登录，再通过 `callContainer` 调用同一套 `/api/...`。
- `BattlePrototypeBootstrap` 提供 `Rewarded Ad Mode` 和 `Rewarded Video Ad Unit Id`。Editor 下用 `EditorMock`，抖音小游戏包里切到 `DouyinRewardedVideo` 并填写平台广告位 ID。
- AI 按随机命中率出手，会打中也会打偏。
- 双方距离超出单屏，回合开始时镜头回到当前出手方。我方回合时我方位于视图左下，敌方回合时敌方位于视图右下。
- 视野右侧显示敌方高度箭头和双方水平距离。
- 投射物镜头跟随限制在双方之间，未命中时最多追到对手一侧。
- 一局结束后显示胜负结算、铜钱/材料奖励；胜利按钮进入下一关，失败按钮重试当前关。

后续做正式场景时，再把 bootstrap 生成的临时图形替换成角色模型、骨骼动画、地图、技能特效和正式 UI。

## 阶段 1 目标

先验证手感，不追求美术。只需要能拖拽、看到轨迹、发射、命中、扣血、切回合。
