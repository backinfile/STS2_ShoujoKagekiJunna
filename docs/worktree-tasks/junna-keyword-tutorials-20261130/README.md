# junna-keyword-tutorials-20261130

## 原始用户输入

1.
> 读取分析下游戏本体的教程引导，你来为飞矢和知识两个关键字创建教程

2.
> /worktree-task

3.
> 录制视频看看效果

## 简要任务计划

1. 在独立 worktree（`../worktrees/STS2_ShoujoKagekiJunna/junna-keyword-tutorials-20261130`，分支 `codex/junna-keyword-tutorials-20261130`）中建立基线，原工作区分支 `main`（`03e2f3c`）。
2. 分析《杀戮尖塔 2》本体的教程/新手引导（FTUE）机制，包括基类、UI 布局、本地化文本、存档完成标记、触发时机及与多模态弹窗的交互方式。
3. 核对星见纯那 Mod 中「飞矢」与「知识」两个核心关键字的现有实现、HUD 锚点、触发节点、中英文本地化与依赖结构。
4. 参照本体 FTUE 规范设计与实现「飞矢」与「知识」两个教程引导，兼容多版本游戏 API，包含中/英文本地化、独立完成状态记录、合理且不打断操作的触发时机以及视觉聚焦与箭头指向表现。
5. 完成多版本构建并在隔离的静默测试游戏实例中验证两个教程的触发、展示、关闭、存档持久化与重置支持。
6. 完善本任务文档、合并提交并同步主分支，等待用户确认合并与清理。

## 结果与变更

已完成星见纯那「飞矢」（`junna_arrow_ftue`）与「知识」（`junna_knowledge_ftue`）两个关键字的本体风格教程引导，并在多版本构建与实机测试中通过验证。

### 本体教程机制分析摘要

- **存档与开关**：由 `ProgressState.EnableFtues` 与 `ProgressState.FtueCompleted`（无白名单限制的 `HashSet<string>`）持久化至 `progress.save`；经由 `SaveManager.Instance.SeenFtue`、`MarkFtueAsComplete`、`ResetFtues` 与控制台 `unsee-popup <id>` 统一管理，测试模式 `TestMode.IsOn` 下自动静默。
- **弹窗容器与高亮**：所有 FTUE 通过 `NModalContainer.Instance.Add(...)` 展示为单模态弹窗（若已有模态框打开则拒绝添加），背景由 `Backstop`（`ZIndex = 0`）压暗；本体通过提高目标节点 `ZIndex` 将焦点元素抬升到压暗层之上。
- **视觉规范**：关键字与机制类教程均采用 `ftue_popup.png` + `shaders/ftue_popup.tres` 边框、`MegaLabel` 金色标题、`MegaRichTextLabel` 富文本正文、`ftue_pointer_arrow.png` 指向箭头及 `ftue_confirm_button.tscn` 确认按钮。
- **跨版本兼容性**：v0.114.0 将 `NFtue` 改为抽象类并新增抽象属性 `SeenOnShowId`，而 v0.107.1 / v0.111.1 / v0.113.1 仍为非抽象类。自定义弹窗直接实现 `Control, IScreenContext` 并复刻 `NFtue` 生命周期（含 `_EnterTree` 登记完成与热键阻断、`_ExitTree` 还原高亮），从而兼容全版本。

### 变更文件

- `ShoujoKagekiJunna/localization/zhs/ftues.json`、`ShoujoKagekiJunna/localization/eng/ftues.json`：新增 `JUNNA_ARROW_FTUE_*` 与 `JUNNA_KNOWLEDGE_FTUE_*` 中/英文本地化文案（由本体 `LocManager` 自动合并至 `ftues` 表）。
- `src/UI/JunnaKeywordFtue.cs`（含 `.uid`）：
  - 实现本体风格 `JunnaKeywordFtue` 模态组件，复用本体贴图、字体、确认按钮与指向箭头。
  - 针对 `CombatSceneContainer`（`ZIndex = -10`）等负层级父容器，高亮时采用绝对 `ZAsRelative = false; ZIndex = 1` 抬升至 `Backstop` 之上，关闭或离树时完整还原。
  - 使用 `GetGlobalTransformWithCanvas()` 精确计算目标屏幕边界并跟踪动画落点（如奖励卡牌 0.5 秒展开动画），自动选择不遮挡目标的弹窗位置并将箭头尖端对齐目标边缘。
  - 实现 `JunnaKeywordTutorials` 触发协调：
    - **飞矢教程（`junna_arrow_ftue`）**：玩家首次打出飞矢并完成布置、在场上进入等待倒计时时触发，高亮悬浮飞矢 HUD 并指向该飞矢。
    - **知识教程（`junna_knowledge_ftue`）**：玩家首次在卡牌奖励界面、选牌界面、商店货架（或战斗手牌兜底）遇到知识牌时触发，高亮并指向对应知识牌（若与本体 `NPowerCardFtue` 等弹窗同屏触发，则顺延至前序弹窗关闭后展示）。
- `src/UI/Arrows/ArrowHud.cs`：在悬浮飞矢完成布置并可见后检查触发飞矢教程。
- `src/UI/Arrows/ArrowHud.Hover.cs`、`src/UI/Knowledge/KnowledgeHoverLinks.cs`：模态弹窗打开期间暂停飞矢悬停预览与知识连线绘制，避免遮挡教程。
- `src/Combat/JunnaCombatHooks.cs`：回合开始手牌就绪后执行知识手牌兜底触发检查。

### 验证结果

- **多版本编译与打包**：
  - `Stable`（v0.107.1）、`Main`（v0.111.1）、`Beta`（v0.113.1 与 Steam v0.114.0）以及 `JunnaModLoader` 均 **0 警告、0 错误**。
  - `tools/assets/generate-card-rules.py --check`、Godot `--import`、`tools/pack.gd` 与 Core 包元数据校验全部通过。
- **实机验证（隔离静默测试实例，零抢焦点）**：
  - 日志确认 `eng/ftues.json` 与 `zhs/ftues.json` 自动合并，无报错或异常。
  - 合法操作打出「强劲的箭」并录制含内录音频（`engine_mix`）视频，确认 `junna_arrow_ftue` 在飞矢完成布置后触发，悬浮飞矢高亮于压暗层之上，红箭头指向准确，点击「了解了！」后正常关闭并还原层级。
  - 战斗奖励界面出现知识牌时，`junna_knowledge_ftue` 在卡牌展开动画后触发，高亮整叠知识牌并准确指向目标，点击「了解了！」后正常关闭。
  - 核查 `progress.save` 已持久化写入 `junna_arrow_ftue` 与 `junna_knowledge_ftue`，重复触发被正确屏蔽，且原生 `unsee-popup` 命令可重置复现。
  - 验证完成后已停止隔离测试进程并清理临时验证实例与中间文件。
  - 应用户要求录制的演示视频（20fps、1280×720、`engine_mix` 内录音频、录制期间无 `cmd` 调用）保存在原工作区 `out/deliverables/junna-keyword-tutorials-20261130/junna-arrow-tutorial.mp4` 与 `out/deliverables/junna-keyword-tutorials-20261130/junna-knowledge-tutorial.mp4`。
