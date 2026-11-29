# 开源 Unity 复用调研

## 调研目标

目标不是找一个游戏来改，也不是复制别人的玩法，而是尽量复用成熟的通用工程思路，减少我们在关卡、存档、事件、配置、加载和调试上的重复造轮子。

本次已把候选仓库克隆到：

```text
/Users/zhangzihao/project/douyin/research/open-source-unity/
```

重点判断维度：

- 是否有清晰许可证。
- 是否适合 Unity WebGL / 抖音小游戏约束。
- 是否和我们当前单场景战斗、配置化闯关、云端存档路线兼容。
- 是否可以只借通用模块，不绑定对方玩法。
- 是否会引入过重依赖、编辑器工具或包体风险。

## 候选仓库结论

| 仓库 | 许可证 | 本地目录 | 结论 |
| ---- | ---- | ---- | ---- |
| [joyixir/game-manager](https://github.com/joyixir/game-manager) | MIT | `research/open-source-unity/joyixir-game-manager` | 最值得参考关卡生命周期模型 |
| [mmtdgn/unity-level-manager](https://github.com/mmtdgn/unity-level-manager) | 未见 LICENSE | `research/open-source-unity/mmtdgn-unity-level-manager` | 只参考结构，不复制代码 |
| [STARasGAMES/Save-System](https://github.com/STARasGAMES/Save-System) | MIT | `research/open-source-unity/starasgames-save-system` | 可参考存档分层和存储接口 |
| [CarterGames/SaveManager](https://github.com/CarterGames/SaveManager) | GPL-3.0 | `research/open-source-unity/cartergames-save-manager` | 不引入代码，只参考功能清单 |
| [robertwahler/jammer](https://github.com/robertwahler/jammer) | MIT | `research/open-source-unity/robertwahler-jammer` | 可参考事件、设置、场景模板；代码偏旧 |
| [roboryantron/Unite2017](https://github.com/roboryantron/Unite2017) | MIT | `research/open-source-unity/roboryantron-unite2017` | 可参考 ScriptableObject 事件/变量/RuntimeSet |

## 1. 关卡生命周期

### joyixir/game-manager

这个仓库最贴近我们下一步要做的“关卡制”通用模块。它的核心不是玩法，而是把关卡拆成：

- `BaseLevelConfig`：每关配置。
- `BaseLevel`：关卡实例，有开始、结束、胜负、奖励、分数、满意度等生命周期。
- `LevelData`：结算结果。
- `LevelManager`：控制当前关卡、尝试次数、胜利推进、失败停留、事件广播。

对我们有价值的点：

- 明确区分“关卡配置”和“战斗执行”。
- 关卡结束统一产出 `LevelData`，结算 UI、奖励、存档只依赖结果对象。
- 关卡开始、关卡准备完成、关卡结束、解锁下一关都通过事件通知。
- 失败、重试、强制胜利、强制失败都有统一状态。
- 胜利后推进关卡，失败不推进。

不适合直接照搬的点：

- 它支持 prefab/scene 关卡加载，而我们首版更适合 `HomeScene + BattleScene`：主页独立，战斗 Scene 里动态切换敌人、Boss 和地图 prefab。
- 它用 `PlayerPrefs` 存玩家关卡进度，我们已经有 `PrototypePlayerProgress`、本地 JSON 和远程 `game-api`。
- 它有“满意度”这类超休闲游戏指标，我们暂时不需要。

推荐做法：

```text
借鉴模型，自己实现轻量版。
```

建议在我们项目里新增或扩展：

```text
StageDefinition
StageEnemyDefinition
StageProgressionConfig
BattleStageResult
StageRewardResult
StageProgressionService
```

这样后续 `TurnBattleController` 不需要知道“第几关该是谁、血量怎么成长、Boss 技能怎么变”，只拿到一份当前关卡快照。

### mmtdgn/unity-level-manager

这个仓库也有可参考点：

- `LevelContainer` 用 `ScriptableObject` 保存所有关卡。
- 支持 `Scene` 和 `Prefab` 两种关卡模式。
- 有 `LoopMode`：顺序循环和随机循环。
- 关卡完成、失败、返回主菜单有事件。
- Scene 模式下有 Loading 进度条。

但没有看到清晰 LICENSE 文件，所以不能复制代码。只保留架构参考：

- 我们可以做 `StageCatalog`，用配置保存普通关/Boss 关定义。
- 后期如果章节地图真正拆成多个 Unity Scene，再参考它的 Loading 进度思路；当前每 10 关换地图 prefab 即可。

## 2. 存档系统

### STARasGAMES/Save-System

这个仓库比很多 PlayerPrefs 包更接近“可扩展存档系统”。核心结构：

- `SaveSystem` 组合 `GameStateManager`、`IStorage`、`RuntimeInstancesManager`。
- `GameStateManager` 负责收集和加载可保存对象。
- `IStorage` 抽象存储后端。
- `Saveable` / `ISaveableComponent` 负责组件级保存。
- Runtime instance 模块可保存运行时生成的对象。

对我们有价值的点：

- 存档系统分层很清楚：状态收集、存储后端、运行时实例管理分开。
- JSON 作为开发期存档格式是合理选择，便于调试和版本迁移。
- 存储后端抽象很适合我们本地 JSON、抖音云数据库、远程 API 共存。
- README 里强调加密不能替代服务端校验，这和我们后续广告奖励、金币、材料、在线对战校验方向一致。

不建议整体引入的原因：

- 它依赖 `Guid-References`、Newtonsoft.Json for Unity 等包。
- 我们当前主要保存的是玩家进度，而不是复杂场景对象状态。
- 抖音小游戏首包和 WebGL 兼容优先，存档系统不能太重。

推荐做法：

```text
不整体引入，吸收存储接口和状态版本化思想。
```

我们当前已经有：

```text
IProgressService
LocalJsonProgressService
HttpProgressSyncService
game-api /api/save
```

后续可以补：

```text
IProgressStorage
LocalFileProgressStorage
PlayerPrefsProgressStorage
RemoteProgressStorage
ProgressSaveVersion
ProgressMigration
```

这样既保留小游戏的轻量，也避免将来存档字段越来越多时失控。

### CarterGames/SaveManager

这个仓库功能成熟，README 里包含：

- ScriptableObject Save Objects。
- SaveValue。
- Save Slot。
- Editor save window。
- Save captures。
- Encryption。
- WebGL support。
- 自定义保存位置。

但许可证是 GPL-3.0，不适合直接并入我们这个商业化小游戏项目。结论：

```text
不复制、不引入，只参考功能清单。
```

可参考的产品能力：

- 后期如果我们要做多个存档槽，可以参考 Save Slot 概念。
- Editor 下最好有调试存档查看/清空/改数值入口。
- 存档后端要能切换 LocalFile、PlayerPrefs、Cloud API。
- 广告、金币、材料不要只信客户端存档。

## 3. 事件与解耦

### roboryantron/Unite2017

这是 Unity 官方演讲“Game Architecture with Scriptable Objects”的示例项目。核心思想：

- `GameEvent`：用 ScriptableObject 作为事件资产。
- `GameEventListener`：场景对象订阅事件并触发 UnityEvent。
- `RuntimeSet<T>`：运行时对象集合。
- `FloatVariable`、`StringVariable` 等：配置化变量。

对我们有价值的点：

- UI、音效、特效、战斗逻辑可以通过事件解耦。
- 角色配置、技能配置、关卡配置可以逐步转成 ScriptableObject。
- RuntimeSet 可用于管理当前战场的投射物、敌人、帮手、特效对象。

短期建议：

```text
先不引入 ScriptableObject Event，继续用 C# event。
```

原因是当前原型脚本数量还少，直接上 SO Event 会增加编辑器资产和调试成本。等局内 UI、音效、特效、引导、平台服务都变多时，再做一层 `BattleSignals` 或 `GameEvent`。

### robertwahler/jammer

这个项目是 Unity game jam 模板，年代较老，但有几个通用点值得参考：

- 类型安全事件系统。
- `BaseScene` 自动保证 GameManager 存在。
- 单场景/多场景都能启动测试。
- `Settings` 用 JSON 文件代替 PlayerPrefs，并在 WebGL 下切 PlayerPrefs。
- Debug overlay、日志级别、测试结构。

不建议直接引入：

- Unity 版本很旧。
- 项目里包含较多 vendor asset 和旧测试工具。
- 我们的目标是抖音小游戏，很多桌面打包/Itch/Ruby task 用不上。

可吸收：

- `Settings` 的“Editor 和 WebGL 使用不同存储后端”思想。
- 类型事件系统的写法可作为未来 `BattleEventBus` 参考。
- 从任意场景启动时自动补齐管理器，这对后期多场景调试有帮助。

## 对爆裂高手的推荐复用路线

### 立即采用的思想

1. 关卡结果对象

```text
BattleStageResult
stageNumber
enemyId
enemyName
winStatus
forcedStatus
turnCount
earnedCoins
earnedMaterials
score
attempt
```

2. 关卡配置和运行快照分离

```text
StageDefinition      # 静态配置
ResolvedStage        # 当前关经过成长曲线计算后的最终数值
StageEnemyDefinition # 敌人/Boss 外观、武器、技能配置
```

3. 存档版本化

```text
progressSaveVersion
currentStage
bestStage
stageAttempts
```

4. 存储后端继续抽象

```text
Local JSON
PlayerPrefs / WebGL fallback
HTTP game-api
Douyin callContainer
```

### 暂缓采用

- 完整 scene-based level manager。
- 复杂 Saveable 组件级场景存档。
- Save slots。
- ScriptableObject Event 全量架构。
- Runtime instance 持久化。

这些不是没用，而是首版会增加包体、资产数量和调试成本。我们现在更需要先把“战斗可玩 + 关卡变难 + 升级有用”闭环做出来，并按 `HomeScene + BattleScene` 的边界逐步拆分。

### 明确不采用

- GPL-3.0 项目的源码。
- 没有 LICENSE 的仓库源码。
- 带大量 Editor 工具、测试框架、外部 vendor asset 的完整模板。
- 和抖音小游戏无关的桌面发布脚本、Steam/Itch 支持、复杂场景启动器。

## 下一步落地建议

下一次开发 PvE 闯关时，建议按这个顺序做：

1. 在 `PrototypePlayerProgress` 增加 `currentStage`、`bestStage`、`stageAttempts`。
2. 在 `BattlePrototypeConfig` 增加 `StageProgressionConfig` 和 Boss 列表。
3. 新增 `ResolvedStage`，战斗开始前把当前关卡解析成最终敌人数值。
4. `TurnBattleController` 只读取 `ResolvedStage`，不直接写关卡成长公式。
5. 结算时生成 `BattleStageResult`，由结果统一驱动奖励、存档、UI 和下一关推进。
6. 地图按章节配置为 prefab，在 `BattleScene` 内加载和替换，不做一关一个 Unity Scene。
7. 文档里保留以上开源仓库作为参考来源，但实现代码保持我们自己的轻量版本。

这个路线能吃到开源项目的经验，又不会被别人的框架拖着走。
