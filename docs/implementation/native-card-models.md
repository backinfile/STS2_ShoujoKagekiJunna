# 原版卡牌怎么实现，工作台卡牌怎么同步

本地样本来自《杀戮尖塔 2》v0.114.0（构建 a7b9a9c0）的 `sts2.dll`。以下按程序集中的类型名、方法名列出，便于用 ILSpy 复核。

## 一张牌的定义和行为放在哪里

| 责任 | 原版实现 |
| --- | --- |
| 基础定义 | `Backflip : CardModel` 在构造函数声明费用 1、技能、普通、目标为自己。`CanonicalVars` 声明格挡 5 和抽牌 2；`GainsBlock` 明确这张牌会获得格挡。自带关键词由相应卡牌覆盖 `CanonicalKeywords` 声明，例如 `ThinkingAhead` 声明消耗。 |
| 出牌与选择 | `Backflip.OnPlay()` 先调用 `CreatureCmd.GainBlock`，再调用 `CardPileCmd.Draw`。`TrueGrit.OnPlay()` 自己处理是否升级：基础版用战斗的选牌随机数随机选手牌消耗，升级版使用 `CardSelectCmd.FromHand` 让玩家选择。 |
| 升级 | `CardModel.UpgradeInternal()` 提升等级，调用该牌的 `OnUpgrade()`，随后重新计算动态变量。具体改哪项写在具体牌上，见下表。 |
| 附魔 | `Steady.OnEnchant()` 给当前牌添加 `Retain`。牌的升级入口不重新施加稳定。回合末读取 `CardModel.ShouldRetainThisTurn`，检查保留关键词或单回合保留状态。 |
| 持续能力 | `MachineLearning.OnPlay()` 以牌上的抽牌数施加 `MachineLearningPower`。这个 Power 使用可叠加的 `Amount`，在 `ModifyHandDraw` 中给持有者的正常回合抽牌数加上层数。`CombatManager` 把这个钩子用于正常回合抽牌量计算；它与稍后触发的 `AfterPlayerTurnStart` 是两个时点。 |
| 共同机制 | `BladeDance` 和 `CloakAndDagger` 各自决定要生成几张小刀以及先做什么，都调用 `Shiv.CreateInHand`。这个方法负责创建小刀并通过 `CardPileCmd.AddGeneratedCardsToCombat` 把它们加入手牌。 |
| 卡池、开局、文案 | `DefectCardPool.GenerateAllCards()` 用 `ModelDb.Card<T>()` 列出卡池成员，角色 `Defect` 提供起始生命、牌组和遗物。`CardModel.Description` 按模型 ID 读取本地化条目；`GetDescriptionForPile` 将动态变量和升级显示状态填入文案。 |

## 升级的四种实际写法

| 原版牌 | 写在这张牌上的升级 |
| --- | --- |
| `Backflip`、`Skim` | 前者只给格挡加 3，后者只给抽牌数加 1，调用对应变量的 `UpgradeValueBy`。 |
| `DoubleEnergy` | 调用 `EnergyCost.UpgradeBy(-1)`，费用从 1 变 0，原有消耗不变。 |
| `MachineLearning`、`ThinkingAhead`、`EchoForm` | 分别只添加固有、移除消耗、移除虚无。这些都是各自升级设计中的明确变化。 |
| `TrueGrit` | `OnUpgrade()` 把格挡加 2；随机消耗改为自选消耗的行为差异，由这张牌自己的 `OnPlay()` 按 `IsUpgraded` 处理。 |

## 工作台同步的实现约定

1. 按变动牌逐张核对基础效果、升级差异、目标、时机和关联牌，找一个机制相近的原版实现。将结果落实到该牌的 C# 模型，再同步牌图、卡池成员和本地化。
2. 单张牌声明自己的数值、自带关键词和出牌顺序。升级只更改设计中发生变化的项目。卡面取实际用于结算的动态变量；提示中的「消耗」和牌自身拥有消耗关键词是两件事，例如 `TrueGrit` 提示消耗是因为它能消耗其他牌。
3. 持续行为放在拥有这项行为的能力类中。选择事件时核对效果发生在正常抽牌阶段、回合开始回调，还是某次出牌之后。需要叠加数值就使用能力层数；效果需要区分来源、剩余次数或回合时，再由相应能力保存状态。
4. 共享飞矢部署、知识组查询、生成关联牌等有明确意义的机制。每张牌决定调用哪些机制、调用几次、按什么顺序调用。卡池成员、图片和本地化可以批量同步，模型注册随单卡维护；单卡行为不按中文描述猜测，也不汇入按设计 ID 分派效果的总表。

## 项目入口

- 卡牌在 `src/Models/Cards/` 声明自己的构造参数、数值、关键词和升级差异。卡面模板和实际结算引用同一动态变量。新增变量用效果名称命名。
- 卡牌对应的持续能力在 `src/Models/Powers/`。单纯叠加的效果使用原生 `PowerCmd.Apply<T>` 和 `Amount`。需要每次施加分别触发、记录来源或追踪次数的效果可复用 `CardGrantPower`，各能力自己实现触发和层数说明。
- `tools/assets/generate-card-catalog.py` 输出卡池资料、本地化与图片。`tools/assets/generate-card-rules.py --check` 检查模型注册、提示资料及数值字段。同步变动牌时同时更新对应模型和资源，再验证这次改变的游戏入口。

## 对应到「掌舵」

「掌舵」自己声明回合抽牌数 1，升级只加 1。出牌时由它施加自己的持续能力，处理「星象」「天候」降费；后续抽牌在掌舵能力的回合开始回调中按施加顺序分别进行。原生抽牌命令每次调用都会检查能否抽牌，因此保留每次施加的抽牌数。稳定继续由附魔赋予保留。若以「机器学习」作参照，应先核对是否要改变正常回合抽牌量；把额外抽牌从回合开始回调移入正常抽牌阶段会改变结算时机。
