# 掌舵升级后丢失保留

## 原始请求

~~~~text
# AGENTS.md instructions for <repository>

<INSTRUCTIONS>
# Global workspace conventions

- Create Git worktrees under `../worktrees/<projectName>/<task-slug>` relative to the repository root. Do not place worktrees directly alongside the repository in its parent directory.

<!-- set-global-rules:start -->
## 用户协作约定

### 表达偏好

请在所有回答及你撰写的内容中遵循以下表达偏好：

1. 直接说明结论、事实、理由和必要步骤，语气自然、明确。详细程度按任务需要展开，保留有价值的解释、推导、依据、例子和细节。精简的对象是赘述。

2. 对准备添加的反面解释、范围声明、保留说明和风险提醒，先判断：删去这句话，是否会实质改变我对答案、结果状态或下一步行动的理解？如果不会，且它主要用于预防假想误解、提前免责或凑齐注意事项，就直接删除。不要换一种委婉说法保留同样的冗余信息。

3. 优先正面陈述“是什么、能做什么、已经做了什么、为何如此”。避免无端追加“这只是……不代表……”“这并不意味着……”，避免主动罗列没做什么、未涉及什么和不保证什么。“不是……而是……”仅在对比或纠错确有帮助时使用，避免成为惯用句式。

4. 让结论的强度与证据一致。将必要的对象、条件、数据范围和实际状态直接写进结论。证据充分时明确判断；确有不确定性时，指出具体不确定之处及其影响。避免反复堆叠“可能、一定程度上、相对而言”等弱化词。

5. 直接回答问题、解释机制、纠正错误所需的否定句正常使用。对于我明确要求说明的事项，以及省略后会造成实质误解的重要限制、失败或未完成事项，应准确交代。根据重要性放在相关结论旁或简短的状态说明中，优先用一句话说清具体事实及影响，下一步按需补充。避免孤立地写“未验证”“不保证”“仅供参考”，也不要机械增加“风险提示”“局限性”等段落。

6. 撰写文档、介绍、邮件等成稿时，按目标读者的需求组织正文。必要的制作过程说明放在交付说明中；成稿聚焦读者需要的内容，避免混入对自身工作范围的解释、假想争议和例行免责声明。

7. 输出前自行检查并清理上述赘述，直接交付整理后的答案。无需复述这些偏好，也无需宣布你已遵守。

### 修改、设计与测试

- 进行修改任务时使用最小改动。
- 修复 bug 时，先查明并修复根本原因，不以容错、兜底或补漏逻辑代替根因修复。
- 进行设计类任务时，文本内容面向使用者生成。明确区分“实现要求”和“面向用户的文本”，实现要求只用于指导实现，不写入面向用户的文本；用户侧内容保持简洁、易理解。少用标语和 slogan。界面文案只保留名称、数量、状态和必要的按钮文字。操作提示、辅助说明、副标题、帮助文案及设计解释，仅在我明确要求时添加。功能通过布局、图标和交互体现。交付前删除所有自行添加的多余说明。
- 进行任务时，只自动执行验证当前改动所必需的最小测试；完整、全面的测试等全部工作完成后，再向用户说明测试范围并请求同意，取得同意后执行。
<!-- set-global-rules:end -->

--- project-doc ---

# 项目概况

- 《杀戮尖塔 2》星见纯那角色 Mod，ID：`ShoujoKagekiJunna`；核心机制为飞矢、知识与闪耀。
- 技术栈：C# / .NET 9、Godot 4.5.1（MegaDot）、BaseLib 3.4.8
- `src/Combat/` 按飞矢、卡牌、伤害、知识分组，`src/UI/` 存放 HUD、卡面与动画，`src/Models/` 定义游戏模型。目录调整沿用已有命名空间及 Godot UID，保持类型引用兼容。
- `data/card-pool.json` 为编译时嵌入的运行卡池，`ShoujoKagekiJunna/` 为游戏资源，`docs/design/` 为工作台，`docs/implementation/` 为实现记录，`tests/Integration/` 为独立测试模组。公共构建配置在 `Directory.Build.props`。
- 构建：`./build.ps1 -CorePackage <Core发行目录>`；产物为 `dist/ShoujoKagekiJunna/`，运行时依赖独立 Core 与 BaseLib 工坊条目。`tools/prepare-workshop.ps1 -CoreWorkshopId <Core工坊ID> -PreviewImage <预览PNG> -OutputDirectory <新目录>` 生成仅含 Junna 的工坊工作区及必需物品配置。

# 卡牌效果实现

- 实现卡牌效果时，优先查找游戏本体中的类似效果，参考其实现。
- 保留卡牌原描述的措辞，优先在原句中实时预览数值。原描述无法承载实时预览时，在牌面补充括号备注。备注只用一句简短的无逗号文案。

# 卡牌入堆位置

- 生成或复制到抽牌堆时必须显式指定位置。未明确置顶或置底的生成、复制及知识附带发牌使用 `CardPilePosition.Random`，复用原生生成事件与同步随机数。定向抽取先置顶再走正常抽牌，永久牌组发放按牌组规则处理。修改时按[卡牌入堆位置约定](docs/implementation/card-pile-placement.md)核对位置、数量、版本、原牌序及实际入口，保留同类回归结果。

# 工作台编辑

少女歌剧工作台的前端、MCP 服务和部署统一由 [Core 仓库](https://github.com/backinfile/STS2_ShoujoKagekiCore/blob/main/tools/workbench/README.md) 维护。工作台内容使用 Core 的 `shoujo_workbench` 并指定 `modId: "junna"` 读取和修改；旧 `junna_workbench` 连接兼容纯那默认工作区。具体流程见 [docs/design/AGENTS.md](docs/design/AGENTS.md)。

- 主台部署在 `vipcloud`，由 `junna-workbench.service` 运行。程序入口为 `<workbench-service-directory>`，主台数据为 `<workbench-state-database>`，内部连接配置为 `<workbench-private-backend-config>`。图片保存在 `<workbench-assets-directory>/`，通过 HTTP 哈希地址读取；历史和请求回执与条目一起由 SQLite 事务持久化。`state.json` 为迁移前备份。
- 公开只读页为 `https://junna.17181718.xyz/`，编辑页与 MCP 使用该域名下的 HTTPS 长路径，未设置 IP 白名单。服务器网关与 MCP 分别监听 `127.0.0.1:54828`、`127.0.0.1:54829`，HTTPS 路由位于 `<workbench-nginx-config>`。
- 当前长路径及密钥读取 Core 仓库 `tools/workbench/local-save.config.json` 的 `remoteURL`、`remoteToken`。编辑页地址为 `remoteURL + '/'`，MCP 接口为 `remoteURL + '/mcp'`。私有连接配置保存在 Git 忽略范围内。
- 当前会话尚未加载工作台工具时，在 Core 仓库运行 `node tools/workbench/mcp-client.cjs <工具名> <参数JSON文件>`，在参数中指定 `modId: "junna"`。入口轮换后，已启动的 STDIO 客户端需要重新连接，命令行客户端会读取最新配置。源码修改使用普通文件工具，工作台内容由云端 MCP 持久化。部署流程以 [Core 部署说明](https://github.com/backinfile/STS2_ShoujoKagekiCore/blob/main/tools/workbench/deploy/README.md) 为准。
- 网页首次加载 `/snapshot.json`，之后通过 MCP 按 revision 同步增量。公开快照由独立发布进程更新；完整图片与历史在导出时读取。迁移后继续复用原有条目版本、assetId 和 requestId。

# 契合设计

以下精选自工作台的长期约定。设计前通过 MCP 读取 `styles` 中对应规则、已确认用词及相关卡牌的当前内容。

- 以当前牌效选择卡名、契合和图片，核对名称、类型、效果、体系主题、图片、组内关系与来源；契合调整采用最小改动，保留当前机制、数值及用户正在调整的牌面。
- 飞矢可用物理箭、言叶或星：分别表现瞄准与命中、话语的传递与抵达、追寻与飞行轨迹。按实际子类型选图，攻击飞矢体现主动攻击，准备与辅助飞矢体现准备、等待及完成后的收益。
- 知识契合由学习行为或有明确内容与来源的知识承担。典籍先确认纯那在原作或角色访谈中阅读、引用、演绎的直接联系，再选择内容；人物档案围绕对应人物的身份、经历与专长。同组主牌与关联牌围绕同一知识关系，可呈现释义、例证、推导、应用与成果。
- 能量的通用契合使用星星，以点亮、汇聚、留存和延续对应收益；飞矢中的星突出轨迹与抵达。有直接原作或知识来源的牌可沿用原名，以具体内容衔接收益。跨体系牌以主体系契合为主。
- 卡名优先选对应场景中已核对的连续原词，保持原意；缺少合适原词时选自然、完整的常用概念、动作或物件名。普通卡名通常7字以内，保留原句优先于机械限字；核对常见谐音及用户已否定的名称。原文、译名、概括名和设计解释分别记录。不要使用自造词。
- 卡名、契合与卡图共同体现牌的用途：攻击突出出手、弹道、命中或进攻性的论辩与言叶运用；防御突出抵挡、保护与应对；准备和积累采用相应动作与物件。配图优先用原作画面，在实际卡框与飞矢遮罩中检查脸、手、武器和动作方向，清理字幕、水印及录制界面干扰。不同牌采用有区分的构图，相邻帧或同一动作的换裁切也纳入重复检查。
- 改名、换图或重选契合后，同步基础与升级文本的牌名引用、关联牌、知识组标题、契合池、出处及提示，并复查相关卡面、引用跳转、重名和重复图。复用备用或退役素材时，按新牌当前效果更新解释与关联，保留素材出处。

# 图片素材处理

- 查找原作卡图时，优先在 [Xenodude Scribbles](https://xenodude.com/) 检索对应作品与话数，查看无字幕原帧并读取原尺寸图片。已确认 TV 第9话拥抱镜头来源：[第9话截图与评论](https://xenodude.com/2018/09/09/revue-starlight-ep-9-original/)。

图片需要用本地去ai摩尔纹工具处理。所有生成的图片在交付前都必须处理一遍，去除摩尔纹与生成伪影。优先复用项目已安装的 Artifact Cleaner，按原尺寸对比处理前后，检查眼镜、发丝、弓弦和服装边缘；保留生成原图，并记录本地处理工具、参数与成品路径。

# STS2 MCP 连接与使用
使用 MCP 操作 STS2 时，需要读取其mcp readme文档。默认使用最小化+静音来启动游戏进行测试, 需要选择一个随机端口号避免和其他任务冲突。

不测试教程，解锁等内容时，直接以满解锁（unlock all）状态启动游戏即可。

使用mcp进行任务时，需要录制视频给用户看效果， 录制前准备好环境，录制中尽量不要调用cmd等其他直接修改的操作了，应使用游戏合法操作继续进行。

除非用户明确要求交付或保留，测试录像、截图等临时验证素材在验证完成后直接删除。

</INSTRUCTIONS><environment_context>
  <cwd>.</cwd>
  <shell>powershell</shell>
  <current_date>2026-12-08</current_date>
  <timezone>Asia/Shanghai</timezone>
  <filesystem><workspace_roots><root>.</root><root>&lt;Karen仓库&gt;</root><root>&lt;卡牌研究仓库&gt;</root><root>&lt;Nana仓库&gt;</root><root>&lt;游戏MCP仓库&gt;</root><root>&lt;Core仓库&gt;</root></workspace_roots><permission_profile type="disabled"><file_system type="unrestricted" /></permission_profile></filesystem>
</environment_context>
~~~~

```text
[$worktree-task]($worktree-task)  掌舵升级后，稳定附魔的保留效果丢失了，什么原因
```

用户随请求提供的技能内容如下。

```text
<skill>
<name>worktree-task</name>
<path>$worktree-task</path>
# Worktree Task

Complete the requested change in a temporary worktree, then integrate it safely into the branch that was current when the task began.

## Rules

- Capture the original checkout, branch, and revision once; never re-infer the integration target.
- Refuse an active Git operation. If the original checkout is dirty, warn that its uncommitted changes will not enter the worktree, preserve them untouched, and proceed from the current branch's latest commit by default.
- Place the worktree at `../worktrees/<projectName>/<task-slug>` relative to the repository root, unless repository instructions override it.
- Perform all modification and verification work inside the worktree.
- Keep a task document under `docs/worktree-tasks/<task-slug>/` inside the worktree and include it in the task commit, so it survives integration and worktree cleanup.
- Sanitize every document tracked by Git or being added to Git, including existing unchanged documents. Replace sensitive data such as private personal details and credentials with descriptive placeholders while preserving meaning.
- Use repository-relative paths in persisted documents and express worktree locations relative to the repository root. Never persist local absolute paths, including in quoted user input or Markdown links. Use descriptive placeholders for paths outside the repository and `$skill-name` for local skill references. Tool calls and safety checks may use absolute paths internally.
- Do not perform remote operations or rewrite existing original-branch history unless explicitly requested.
- For implementation, merge, and cleanup confirmation, use `request_user_input_async` when available and permitted; otherwise ask in chat. Ask one short, direct question with the action choices. One explicit confirmation may approve both merging and the listed cleanup; the original task request alone is not merge or cleanup approval.
- Preserve the task branch and worktree whenever a safety check or integration fails.

## Task Document

Use `docs/worktree-tasks/<task-slug>/README.md` by default, with the same task slug as the worktree. Create it before implementation. Keep the input record complete and the plan and results concise:

- **Original user input:** Record the full text of every task-related user message in chronological order, including introductory guidance, skill invocations, constraints, and follow-up corrections. Preserve the original wording and formatting, applying only the sanitization above. Append later messages in full.
- **Brief task plan:** Record the intended approach and main steps; update it when the approach changes.
- **Result and changes:** Summarize the actual completion status, changed files and behavior, verification results, and any remaining work or limitations. If work stops early, record partial progress accurately.

Before each commit, check the input record against the user messages, finalize the result section, and review all Git-tracked documents and documents being added for sensitive data and local absolute paths, including quoted input and link targets. If synchronization changes the implementation or verification results, update the document in the synchronization commit. Preserve the document with the task changes and include its path in the final report.

## Workflow

1. Check the repository state and refuse conflicting worktree paths or branches. Record any original uncommitted state so it can be protected and verified later.
2. Create a uniquely named task branch and worktree from the captured original branch's latest commit. Create the task document with the sanitized user input and brief plan.
3. For a plan-only request, finish and record the plan, then ask whether to implement it in this worktree. Wait for explicit approval to continue on the same branch and worktree; if deferred, preserve the plan and worktree and stop here. Once implementation is authorized, establish a clean baseline, implement the task, and verify it. Complete the task document's result section, then consolidate all task changes, including the document, into one commit before synchronization unless the user or repository policy requires multiple commits.
4. Merge the latest local original branch into the task branch. Resolve conflicts only in the worktree, then verify and commit the synchronized result.
5. Confirm the original checkout is still on the captured branch, its committed HEAD is unchanged since synchronization, and any pre-existing uncommitted state remains intact. If HEAD advanced, repeat synchronization; stop after three races.
6. Show the target branch, task commit, change summary, verification results, any original uncommitted state, and proposed cleanup items once; reuse this summary if already shown. Ask directly whether to merge and clean up, merge and keep, or defer.
7. Only after confirmation, merge the synchronized task branch back without creating an additional integration commit when possible. If integration would overwrite uncommitted state, preserve the worktree and report that integration is pending instead.
8. Verify the committed trees match, checks pass, the original branch contains the consolidated task commit, and pre-existing uncommitted state was preserved.
9. After successful integration verification, remove this run's clean worktree, task branch, and disposable temporary files covered by the cleanup approval, after proving needed content is preserved. Reuse combined approval from step 6 without asking again. If only merging was approved, retain these items until the user approves cleanup; request further confirmation for any additional cleanup items.

Report the resulting branch, commit, verification, cleanup state, and task document path.
</skill>
```

```text
<send_user_message_question_reply>
[{"questionItemId":"[\"request_user_input_async\",\"call_0fe2271525da40b785fcb9b2b71fc045\",0]","question":"要在当前工作树修复这个共用升级逻辑吗？$worktree-task 要求开始实现前确认。","answer":"只保留原因分析"}]
</send_user_message_question_reply>
```

```text
为啥会误删？升级会删关键字？
```

```text
这个逻辑从哪来的
```

```text
`Catalog`  相关逻辑都有啥？
```

```text
你这些代码都不符合本体代码的逻辑和约定，你整理下游戏本地是怎么做的。（我让你从工作台同步卡牌时，要求是功能实现，不要把所有卡牌的逻辑混到一起）
```

```text
你来写一个文档，并在AGENTS.md中添加指引，然后进行全部修复吧
```

```text
不用兼容旧存档
```

```text
<send_user_message_question_reply>
[{"questionItemId":"[\"request_user_input_async\",\"call_0c8a90e29c52464aac76f8f50dad8cf6\",0]","question":"129 个卡牌模型和 26 个能力模型已迁移，文档与 AGENTS.md 指引已完成。三版本编译、132 个模型回归和掌舵实战通过。任务提交 ec88d4f 已在 38a96f7 同步到当前 main。按 $worktree-task，如何合并到 main 并处置任务工作树、分支和临时构建？","answer":"合并并清理"}]
</send_user_message_question_reply>
```

## 排查计划

核对掌舵两版牌面、升级时的关键词更新、稳定附魔赋予保留的时机，以及回合末的留牌条件。

## 结果

掌舵（JK32）升级后每回合的抽牌量从 1 变为 2，卡池里基础和升级版本的 `retain` 都为 `false`（`data/card-pool.json`）。原生稳定附魔在 `Steady.OnEnchant()` 中对牌调用 `AddKeyword(CardKeyword.Retain)`。掌舵的 `OnUpgrade()` 调用 `CatalogCard.ApplyCatalogUpgrade()`，后者直接按 `UpgradedRetain` 决定增删；为 `false` 时调用 `RemoveKeyword(CardKeyword.Retain)`，把附魔添加的关键词也删掉了。

核对了本地游戏程序集中的升级与回合结束路径。普通升级不重新施加稳定，回合末结算读取 `CardModel.ShouldRetainThisTurn`，检查保留关键词或单回合保留。没有其他留牌效果时，升级后的牌会被弃掉。

结论来自源码及游戏程序集静态核对。主工作区已有改动涉及的卡池行位于掌舵条目之外，掌舵升级入口与共用方法在主工作区没有差异。用户选择只保留分析，任务工作树留存，游戏代码未改动。

## 代码来源

提交 `66f6865`（2026-11-04）首次引入卡牌目录。该版本的 `tools/assets/generate-card-catalog.py` 第 142 行从基础、升级描述中分别检查「保留。」以生成 `retain` 和 `upgradedRetain`。`src/Models/CatalogCard.cs` 第 81 行在 `OnUpgrade()` 内直接按升级值添加或删除保留。当时卡池中有四张牌升级获得保留，没有牌升级失去保留。2026-11-21 的 `4ad21b1` 将逻辑整理到 `ApplyCatalogUpgrade()`。当前删除语句仍可追溯至最初提交。

## Catalog 职责

按用户当前主工作区（含未提交改动）梳理。生成脚本从工作台快照提取定义和原生关键词。CardCatalog 加载卡池并提供模型、分类、角色开局与生成查询。CatalogCard 将定义映射到卡牌实例，提供升级、飞矢转换、闪耀耗尽回调及常用出牌动作。CatalogPower 管理持续能力的来源、叠加、触发和显示。CardRules 补充数值字段映射、提示、关联牌和能力计数规则。

卡池 r8044 的 cards 包含 104 个当前条目，另有 28 个 legacyCards。当前条目中，仅「相信我们」升级失去消耗、「理想的国语教科书」升级获得固有；保留和虚无均无升级差异。掌舵升级走 CatalogCard，打出时走 CatalogPower 的独立入口。

## 游戏本地实现对照

按后续要求核对本地 v0.114.0 程序集中的卡牌、能力、附魔、卡池和描述入口。逐卡例子、抽牌时机差别及工作台同步约定见[原版卡牌实现对照](../../implementation/native-card-models.md)。本次交付为实现参考，工作树内只更新了排查文档。

## 实施计划

将原版实现对照移入项目文档并加入 AGENTS 指引；逐卡迁移基础数值、关键词和升级，归位能力和事件，保留卡牌身份、存档及原有时序；更新同步工具，定向验证关键词与模型兼容。

本次以当前卡效为准，旧存档兼容不作为实现与验收条件。

## 实施结果

逐卡声明费用、类型、关键词、动态变量和升级变化，保留独立的主动效果及能力触发。注册信息与闪耀属性归入具体类型，工作台同步仅输出数据、本地化和素材。掌舵的升级只改变抽牌数，附魔保留及按每次施加结算的回合抽牌分别由原有触发入口处理。项目入口见 [AGENTS.md](../../../AGENTS.md) 和[原版卡牌实现与同步约定](../../implementation/native-card-models.md)。

以当前卡池为准，未新增旧存档迁移。定向模型回归验证了 132 个定义的基础状态、升级差值和外部增删的关键词，并使用游戏原生稳定附魔检查掌舵升级后的留牌判定。无限升级与本地化预览 41 项通过。Stable、Main、Beta 三套引用编译通过。

### 主分支同步与实战核对

已同步主分支 `8766d1b`。该提交中的战斗生成限制、独立能力图标，以及「打出知识牌获得能量」的共享进度和显示数值，已落实到对应的新模型。合并后重新编译 Stable、Main、Beta 三种引用并通过 132 个模型的定向回归。

在隔离游戏中，以原生稳定附魔给掌舵附魔并升级。牌面显示保留，结束回合后手牌仍有这张掌舵+。打出后弃牌堆中「天候」与「星象」均为 0 费；下一回合观察到 7 张手牌，其中 2 张来自掌舵。已检查临时录像并删除，测试进程已关闭。全面战斗测试未执行。用户已确认将任务分支合并到 main，清理临时工作树、分支和临时构建。
