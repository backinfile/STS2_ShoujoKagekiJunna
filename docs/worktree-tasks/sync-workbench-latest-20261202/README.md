# 同步纯那工作台最新卡池并安装

## 原始输入

~~~~text
将最新卡池修改到 mod中 [$worktree-task]($worktree-task)  打包并安装到本地
~~~~

~~~~text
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

</skill>
~~~~

~~~~text
继续同步最新的
~~~~

~~~~text
合并到 main 并清理本次工作树和任务分支
~~~~

## 计划

从 main 的 36934da 建立独立工作树。对照最新工作台、已安装的 r6569 和 main 的运行卡池。复用已验证的卡牌实现，同步最新改动，定向验证后打包并更新本地 Steam 安装。提交后等待合并和清理确认。

## 结果

- main 的运行卡池由 r6564 更新至 r6591。复用本地已装 r6569 的「狩猎的Revue」、备用牌和稀有度改动。与 r6569 相比，r6591 将「超越极限」的基础／升级伤害改为 9／10，每类加成仍为 6／8。「狩猎的Revue」与「以光开路」同步工作台措辞。工作台设计备注仍保留旧伤害及减费时限，本次沿用当前基础、升级牌面与其数值。
- 卡池保持 95 张启用牌、73 张奖励池牌和 29 组知识关系。对照快照核对启用牌、配图、知识组和三套程序集的嵌入卡池。Stable、Main、Beta、加载器、资源打包和 Core SDK 校验通过。
- 隔离 v0.114.0 中三张变更牌通过 24 个定向场景、674 项断言，另通过 47 项知识组检查。「超越极限」基础版配齐三类手牌时在正常出牌中造成 27 点伤害。录像与截图核验后删除，隔离实例已停止。
- 发布包为 `dist/Core-2.0.5-Junna-r6591-20261202.zip`，SHA-256 为 `25e18efa75fdc96932840c002972c1bb524b660baa06aa9c9b5c574aa27266d1`。已安装到 `<steam-game>/mods/ShoujoKagekiJunna`，8 个纯那文件和现有 Core 的 12 个文件均与发布包一致。已将 r6569 备份至 `<steam-game>/mod-backups/Junna-before-r6591-20261202-083107-982`。
- 用户确认将本次提交合入 main 并清理本次工作树和任务分支，保留发布包和安装备份。
