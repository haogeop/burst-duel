# 本地工作区备份与恢复

备份日期：2026-12-10。公开仓库：[haogeop/burst-duel](https://github.com/haogeop/burst-duel)。

## 主仓库

仓库根目录即 Unity 工程根目录，保存 `Assets/`（含 `.meta`）、`Packages/`、`ProjectSettings/`、`server/game-api/`、平台模板、开发工具、图标、美术稿和设计文档。Unity 版本为 `6000.3.25f1`。

原来放在工程外的资料已复制入仓库，原文件内容保持一致：

| 原工作区路径 | 仓库中的位置 |
| --- | --- |
| `docs/prefab-refactor/` | `docs/prefab-refactor/` |
| `generated-images/` | `ArtConcept/generated-images/` |
| `outputs/` | `docs/research/` |
| `.workbuddy/memory/` | `docs/development-notes/` |

`docs/development-notes/` 是历史开发记录，其中的操作方法、规划和验证结论保留当时状态；恢复工程时应结合现有代码及最新设计文档判断。

## 历史导出包与参考项目

[完整补充附件（GitHub Release）](https://github.com/haogeop/burst-duel/releases/tag/workspace-backup-2026-12-10) 保存：

- `burst-duel-workspace-extras-2026-12-10.tar.gz`：原工作区中的 `docs/`、`generated-images/`、`outputs/`、`.workbuddy/memory/`，三份旧导出目录 `burst-duel/burstDuel/`、`burst-duel/burstDuel0.1/`、`burst-duel/tt-minigame/`，以及 `research/open-source-unity/` 中的六份参考项目源码快照。
- `workspace-backup-manifest-2026-12-10.json`：附件内每个文件的原路径、大小和 SHA-256，以及主仓库补充文件的校验信息。
- `SHA256SUMS`：上述两个附件的校验值。

参考项目在备份时均没有本地改动。快照保留原项目文件与许可证，以下提交用于追溯来源：

| 本地目录 | 上游仓库 | 提交 |
| --- | --- | --- |
| `cartergames-save-manager` | [CarterGames/SaveManager](https://github.com/CarterGames/SaveManager) | `d4bf4115e185b6cd32395bd5399d647fb438fc2c` |
| `joyixir-game-manager` | [joyixir/game-manager](https://github.com/joyixir/game-manager) | `5b0e0ccdb0223a8ccf8edf4f9fda3f5668bf6143` |
| `mmtdgn-unity-level-manager` | [mmtdgn/unity-level-manager](https://github.com/mmtdgn/unity-level-manager) | `089ea33ffa88e49d896c9f7064b12171bdbca8f6` |
| `robertwahler-jammer` | [robertwahler/jammer](https://github.com/robertwahler/jammer) | `26f8c4576807179ca744b0a2a89ad5ee303d0b38` |
| `roboryantron-unite2017` | [roboryantron/Unite2017](https://github.com/roboryantron/Unite2017) | `59186d60af2cf1f5faf69cd45601607531ba260b` |
| `starasgames-save-system` | [STARasGAMES/Save-System](https://github.com/STARasGAMES/Save-System) | `786fdbfbee00fbe9c738a72c5ea8abc8051a3d77` |

## 恢复步骤

```bash
mkdir douyin
cd douyin
git clone https://github.com/haogeop/burst-duel.git
```

只恢复游戏开发时，用 Unity Hub 添加克隆得到的 `burst-duel` 目录，安装上述 Unity 版本后打开 `Assets/Scenes/BattlePrototype.unity`。Unity 会重建缓存。后端依赖在 `server/game-api/` 下用 `npm ci` 安装。

需要原工作区中的补充资料和历史导出包时，从 Release 下载三个附件，在附件所在目录运行 `shasum -a 256 -c SHA256SUMS`。验证通过后，在上面的 `douyin` 目录下解压 `.tar.gz`，即可恢复资料原来的相对位置。参考项目如需 Git 历史，可按表中上游地址重新克隆并检出对应提交。

可重新生成的 `Library/`、`Temp/`、`Logs/`、`node_modules/`、编辑器个人设置、系统元数据和崩溃日志不属于源码备份；本机凭据和环境变量文件不放入公开附件。
