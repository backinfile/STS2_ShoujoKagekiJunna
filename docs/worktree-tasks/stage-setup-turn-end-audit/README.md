# 布置舞台与本体回合结束结算

## 修改与实机结果

「布置舞台」现在与本体「惊逃」在同一个回合末自动出牌阶段触发，玩家可以赶在手牌回合末效果与虚无消耗前选择材料。持有者检查、一次可选的张数、叠层及飞矢倒计时沿用原规则。

在 v0.114.0 的独立游戏实例中，纯那生命 70、格挡 0，乐加维林族母沉睡。准备好「布置舞台」和两张原生灼伤后，正常打出能力、结束回合、在弹出的手牌选择框中只选一张灼伤，再结束两个回合。只读观察器按卡牌实例记录自动出牌、手牌回合末回调、飞矢倒计时与最终牌堆。

| 时机 | 选中的灼伤 | 对照与生命 |
| --- | --- | --- |
| 第 1 回合结束 | 在本体自动出牌事件中出现，随后部署为倒计时 3 的飞矢，并恢复“不能被打出”关键词。 | 只有另一张灼伤触发手牌回合末效果，生命从 70 降至 68。 |
| 第 2、3 回合开始 | 同一张原牌的倒计时依次为 2、1。 | 生命均为 68。 |
| 第 4 回合开始 | 飞矢到期，同一张灼伤进入弃牌堆。 | 生命仍为 68。灼伤的 2 点伤害来自留在手里的回合末效果。 |

- 运行时代码在 `src/Models/CatalogPower.Rules.cs` 改为覆盖 `AfterAutoPostPlayPhaseEntered`，并从 `src/Models/CatalogPower.Turns.cs` 移除仅供此牌使用的弃牌前转发。
- `tests/Integration/FullCardAuditProbe.cs` 的叠层场景使用一张打击和一张原生灼伤，检查两张原牌均成为 3 回合飞矢。已将 `Workbench3650Probe.cs` 和 `WorkbenchSyncProbe.cs` 的同牌用例同步到实际回调和现行数值。
- 模组和测试模组均编译通过。基础、升级两个 JA87 叠层场景分别通过 35 和 32 项断言。正常结束回合的灼伤对照另外完成一次实机验证。过程录像完成编码，核验后按项目约定删除。

## 修改前的调查

「布置舞台」的选牌晚于本体的回合末自动出牌。铁甲战士的「惊逃」是最接近的参照。两者都在回合末从手牌打牌，「惊逃」在虚无消耗前打出攻击，「布置舞台」在虚无和手牌回合末效果处理完后才选择材料。

### 纯那的结算

- JA87 为 1 费能力，升级降为 0 费。每层每回合最多选 1 张，两张能力叠为一次最多选 2 张，可以选零张。空手时跳过选牌。普通版与升级版的飞矢基础倒计时都是 3。
- 打出能力后，持有者当回合结束就能触发。它在 `CatalogPower.BeforeFlush` 中读取当时的手牌。选中的原牌通过 Core 的自动出牌流程作为飞矢打出，不再支付其能量费用。部署时产生出牌事件，原牌的效果留待飞矢到期结算。
- 以打击为例，第 1 回合末部署时倒计时为 3。没有加速或延时，第 2、3 回合开始时依次变为 2、1，第 4 回合开始时归零并造成伤害。自然推进位于持有者的 `AfterPlayerTurnStartLate`。

### 本体的回合末顺序

本地安装版 v0.114.0（`a7b9a9c0`）中，玩家点结束回合后，相关效果依次经过以下位置。

| 次序 | 引擎调用 | 实际例子 |
| --- | --- | --- |
| 1 | `AfterAutoPostPlayPhaseEntered` | 铁甲战士「惊逃」从手里随机打出可打出的攻击，「彼岸咆哮」从消耗堆打出自身。储君「所向无敌」在抽牌堆顶时打出自身。 |
| 2 | `BeforeSideTurnEnd` | 故障机器人「冰雹风暴」检查是否有冰霜球，有则伤害所有敌人。 |
| 3 | `OrbQueue.BeforeTurnEnd`，随后 `DoTurnEndCards` | 冰霜球先触发被动获得格挡。随后处理手牌中应触发的虚无消耗及手牌回合末效果。比如灼伤造成伤害后离开手牌。 |
| 4 | `BeforeFlush` | 纯那「布置舞台」此时才从剩余手牌选材料。例如回合末原本在手里的灼伤和正常触发消耗的虚无牌，此时都已离手。 |
| 5 | `ShouldFlush`、`FlushPlayerHand` 中的弃牌与保留判定 | 静默猎手「计划妥当」阻止持有者弃掉剩余手牌。本体在更早的步骤已调用「布置舞台」，即使整手保留，也能先选飞矢。 |
| 6 | `AfterSideTurnEnd` | 故障机器人「吞噬暗影」这时才激发球，铁甲战士「黑暗之拥」因虚无消耗而延迟的抽牌也在这一阶段。亡灵契约师常用的灾厄则看受术方：落在玩家身上的灾厄于玩家侧此处检查致死，落在敌人身上则在敌方的 `BeforeSideTurnEnd` 检查。 |

### 判断与依据

若按牌面的“作为飞矢打出”对齐本体，应把 JA87 的选牌部署移到 `AfterAutoPostPlayPhaseEntered`，保留原来的可跳过、叠层多选、倒计时和到期结算。这个调整会让原本将要因虚无而消耗的手牌获得先被布置的机会。

- 本体 `sts2.xml` 的 `AbstractModel.AfterAutoPostPlayPhaseEntered` 明确把回合末自动出牌放在该回调，并在 `PlayerTurnPhase.AutoPostPlay` 下列出「惊逃」「所向无敌」。`CombatManager.EndPlayerTurnPhaseOneInternal`、`DoTurnEnd` 和 `FlushPlayerHand` 确认了实际顺序。项目 Main 参考版 v0.111.1（`cc1f9462`）的回合末阶段顺序、「惊逃」和「计划妥当」与安装版一致。
- 项目入口见 `src/Models/Cards/JunnaCardJA87.cs`、`src/Models/CatalogPower.Rules.cs`、`src/Models/CatalogPower.Turns.cs`。部署、选牌和倒计时见 `src/Combat/Arrows/HandArrow.cs`、`src/Combat/Arrows/ArrowCombat.cs`、`src/Combat/JunnaCombatHooks.cs`。
- 核对了已提交卡池和主目录未提交版本，两者的 JA87 数值和选牌时机一致。`tests/Integration/FullCardAuditProbe.cs` 的 JA87 用例直接调用 `BeforeFlush`，能检查叠层与倒计时，但会绕过虚无与灼伤的先后顺序。`tests/Integration/run-test-subject.py` 则有实际结束回合并将小刀转为飞矢的用例。
- 上述调查依据为修改前的卡池、源码、本地游戏程序集及随附 API 文档。

## 调查计划

核对 JA87 的牌面、能力回调和飞矢生命周期，再从本体战斗循环及各职业实例定位结算顺序。交叉检查主目录中与结论有关的未提交差异。

后续实施：按本体回合末自动出牌阶段部署，实机使用原生灼伤检验选牌、部署、回合末伤害与到期去向。

## 原始输入

<details>
<summary>工作区约定与环境（路径已脱敏）</summary>

````text
# AGENTS.md instructions for <Junna-repository>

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
  <cwd><Junna-repository></cwd>
  <shell>powershell</shell>
  <current_date>2026-12-08</current_date>
  <timezone>Asia/Shanghai</timezone>
  <filesystem><workspace_roots><root><Junna-repository></root><root><Karen-repository></root><root><card-research-repository></root><root><Nana-repository></root><root><MCP-repository></root><root><Core-repository></root></workspace_roots><permission_profile type="disabled"><file_system type="unrestricted" /></permission_profile></filesystem>
</environment_context>
````
</details>

```text
$worktree-task  查查布置舞台的结算，对比下游戏本体职业的回合结束扳机
```

<details>
<summary>随请求提供的工作树技能</summary>

````text
<skill>
<name>worktree-task</name>
<path>$worktree-task</path>
---
name: worktree-task
description: Use when completing a repository change in an isolated Git worktree, consolidating its task changes into one commit, and merging it back to the starting branch.
---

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
````
</details>

```text
<environment_context>
  <current_date>2026-12-08</current_date>
  <timezone>Asia/Shanghai</timezone>
  <filesystem><workspace_roots><root><visualization-workspace></root></workspace_roots><permission_profile type="disabled"><file_system type="unrestricted" /></permission_profile></filesystem>
</environment_context>
```

```text
可以，修改完后你实际测测能不能通过效果来打出灼烧
```
