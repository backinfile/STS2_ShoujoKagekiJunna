# 试镜通知与商店任务牌

## 用户输入

> 事件试镜通知第二个选项修改为 恢复10%生命。你也修改下契合（同步工作台和mod）  $worktree-task

> 不太契合吧

> 商店中刷新出任务牌的逻辑，要求任务牌和正常的卡牌一样走一样的概率，不要固定刷新出来，每次最多出现一张任务牌

> 第二个选项可以用类似先准备准备这种契合

> 合并推送 清理 打包发布包并安装到本地

> 先同步工作台修改

## 随任务提供的技能说明

<details>
<summary>$worktree-task</summary>

~~~~markdown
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
- For merge and cleanup confirmation, use `request_user_input_async` when available and permitted; otherwise ask in chat. Ask one short, direct question with the action choices. One explicit confirmation may approve both merging and the listed cleanup; the original task request alone is not approval.
- Preserve the task branch and worktree whenever a safety check or integration fails.

## Task Document

Use `docs/worktree-tasks/<task-slug>/README.md` by default, with the same task slug as the worktree. Create it before implementation. Keep the input record complete and the plan and results concise:

- **Original user input:** Record the full text of every task-related user message in chronological order, including introductory guidance, skill invocations, constraints, and follow-up corrections. Preserve the original wording and formatting, applying only the sanitization above. Append later messages in full.
- **Brief task plan:** Record the intended approach and main steps; update it when the approach changes.
- **Result and changes:** After implementation, summarize the actual completion status, changed files and behavior, verification results, and any remaining work or limitations. If work stops early, record partial progress accurately.

Before each commit, check the input record against the user messages, finalize the result section, and review all Git-tracked documents and documents being added for sensitive data and local absolute paths, including quoted input and link targets. If synchronization changes the implementation or verification results, update the document in the synchronization commit. Preserve the document with the task changes and include its path in the final report.

## Workflow

1. Check the repository state and refuse conflicting worktree paths or branches. Record any original uncommitted state so it can be protected and verified later.
2. Create a uniquely named task branch and worktree from the captured original branch's latest commit. Create the task document with the sanitized user input and brief plan.
3. Establish a clean baseline, implement the task, and verify it. Complete the task document's result section, then consolidate all task changes, including the document, into one commit before synchronization unless the user or repository policy requires multiple commits.
4. Merge the latest local original branch into the task branch. Resolve conflicts only in the worktree, then verify and commit the synchronized result.
5. Confirm the original checkout is still on the captured branch, its committed HEAD is unchanged since synchronization, and any pre-existing uncommitted state remains intact. If HEAD advanced, repeat synchronization; stop after three races.
6. Show the target branch, task commit, change summary, verification results, any original uncommitted state, and proposed cleanup items once; reuse this summary if already shown. Ask directly whether to merge and clean up, merge and keep, or defer.
7. Only after confirmation, merge the synchronized task branch back without creating an additional integration commit when possible. If integration would overwrite uncommitted state, preserve the worktree and report that integration is pending instead.
8. Verify the committed trees match, checks pass, the original branch contains the consolidated task commit, and pre-existing uncommitted state was preserved.
9. After successful integration verification, remove this run's clean worktree, task branch, and disposable temporary files covered by the cleanup approval, after proving needed content is preserved. Reuse combined approval from step 6 without asking again. If only merging was approved, retain these items until the user approves cleanup; request further confirmation for any additional cleanup items.

Report the resulting branch, commit, verification, cleanup state, and task document path.
~~~~

</details>

## 计划

- 从 `main` 的 `116ccb7` 建立独立工作树，保留原检出的未提交改动。
- 核对工作台的事件与风格约定，并参考本体按百分比恢复生命的事件选项。
- 同步第二个选项的回血和契合文案，定向验证实机结算与选项显示。
- 对照本体商店的生成流程，让任务牌参与同一候选抽取，并限制一间商店最多一张。
- 同步工作台最新卡池，并验证变更的任务牌结算。
- 合并并推送 `main`，打包并在本地安装 0.1.2，再清理本次工作树。

## 结果

- 工作台事件 `FIT_EVENT_JE03` 在 r6778 更新并回读确认。第二个选项为「先准备一下」。纯那记下试镜时间，随后在奈奈陪伴下休息。开场与结果参照 TV 第 2 话的第 100 届圣翔祭试镜通知及奈奈在保健室照看纯那的片段。Mod 的中英文资源均同步了文案。
- Mod 使用本体事件的 `HealVar` 与 `CreatureCmd.Heal`。按最大生命值的 10% 向下取整，选项显示点数，结算受生命上限限制。新结果保存为 `REST`，历史 `LEAVE` 结果沿用原结尾文字。
- 工作台商店机制 `ME_SHOP_QUEST` 在 r6779 更新并回读确认。商店使用原生稀有度和候选抽取，任务牌在普通技能牌档与同档牌等权竞争。已有任务牌时，其余货位和补货从原池抽取。任务牌上架后保留原类型和折扣。
- Stable、Main、Beta、加载器、Godot 资源导入与 PCK 打包通过。
- v0.114.0 隔离实机中，「先准备一下」在最大生命值 70 时显示恢复 7 点，点击后从 50 恢复到 57 并进入事件结尾。相同回血逻辑此前验证过从 68 恢复到 70 时受生命上限限制。
- v0.114.0 抽取 40 家商店，其中 28 家没有任务牌，12 家各出现 1 张。两个技能牌货位分别抽中 5 次和 7 次，3 张启用的任务牌均出现且均有折扣。持有信使时购买另一格技能牌，补货后仍只有原任务牌。买走该任务牌后原货位补入普通技能牌。两项实机变更均录制并核对画面。
- 运行卡池、两份牌面本地化和 105 张启用牌的效果条目同步到 r6779。「日复一日」达到 25 张时奖励 5 点最大生命值。「一起创造吧」累计永久添加或移除 3 张后奖励 5 张「朋友！」，沿用旧存档的进度字段。
- 新版验证通过 10 项定向实机断言，覆盖任务入组直接完成、添加与移除混合计数、战斗临时牌、存档序列化、奖励数量与闪耀。
- 起始 `main` 上 r6764 和 `0.1.2` 的未提交同步内容已纳入本次提交。发布包沿用 Core 2.0.5 与 Junna 0.1.2 的双目录 ZIP 格式。
