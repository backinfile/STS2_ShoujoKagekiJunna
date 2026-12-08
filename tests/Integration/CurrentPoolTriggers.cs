using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

internal sealed partial class AuditScenario
{
    private async Task CheckDistantStars()
    {
        Check("遥远星辰是独立能力牌", !CardCatalog.IsKnowledge(_source) && KnowledgeCombat.Group(_source) == null, true);
        Check("遥远星辰牌面显示本回合的力量和敏捷", _source.GetDescriptionForPile(PileType.Hand).Contains("在当回合获得"), true);
        await ClearCards();
        await Play(await Add("JB01"));
        Check("支付正费用不触发力量", player.Creature.GetPower<StrengthPower>()?.Amount ?? 0, 0);
        Check("支付正费用不触发敏捷", player.Creature.GetPower<DexterityPower>()?.Amount ?? 0, 0);
        var free = await Add("JB01");
        CostChanges.SetFixed(free, 0);
        await Play(free);
        var strength = player.Creature.GetPower<JunnaDistantStarsStrengthPower>();
        var dexterity = player.Creature.GetPower<JunnaDistantStarsDexterityPower>();
        Check("零费获得1点临时力量", player.Creature.GetPower<StrengthPower>()?.Amount, 1);
        Check("零费获得1点临时敏捷", player.Creature.GetPower<DexterityPower>()?.Amount, 1);
        Check("使用原生临时力量和敏捷的能力期限", strength != null && dexterity != null, true);
        if (strength == null || dexterity == null) return;
        await strength.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
        await dexterity.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
        Check("回合结束收回临时力量", player.Creature.GetPower<StrengthPower>()?.Amount ?? 0, 0);
        Check("回合结束收回临时敏捷", player.Creature.GetPower<DexterityPower>()?.Amount ?? 0, 0);
    }

    private async Task CheckNewWorkbenchCards(Selector selection)
    {
        await ClearEffects();
        await ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>()).BeforeCombatStart();
        var source = await Add(Id, upgrade: upgraded);
        switch (Id)
        {
            case "U_CARD_178":
            {
                var material = await Add("JB02", PileType.Discard, upgrade: true);
                await Play(source);
                var arrow = ArrowCombat.Find(material);
                Check("弃牌中的升级原牌作为三回合飞矢打出", arrow is { Remaining: 3 } && material.IsUpgraded, true);
                Check("格挡等到飞矢完成", player.Creature.Block, 0);
                await Finish(material);
                Check("到期结算升级防御", player.Creature.Block, 8);
                Check("材料回到弃牌堆", material.Pile?.Type, PileType.Discard);
                break;
            }
            case "U_CARD_179":
            {
                using var single = KnowledgeCombat.SingleCard();
                var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
                var first = player.RunState.CreateCard(CardCatalog.Model("JK49B"), player);
                var second = player.RunState.CreateCard(CardCatalog.Model("JK49B"), player);
                var plain = player.RunState.CreateCard(CardCatalog.Model("JB01"), player);
                var cards = new[] { permanent, first, second, plain };
                foreach (var card in cards) await CardPileCmd.Add(card, PileType.Deck, skipVisuals: true);
                try
                {
                    var knowledge = player.Deck.Cards.Where(card => CardCatalog.IsKnowledge(card) && card.IsUpgradable).ToArray();
                    source.DeckVersion = permanent;
                    Shine.SetState(permanent, 1, 6);
                    Shine.SetState(source, 1, 6);
                    await Play(source);
                    Check("耗尽时等待战后选择", knowledge.Count(card => card.IsUpgraded), 0);
                    var room = player.RunState.CurrentRoom as CombatRoom;
                    var reward = room!.ExtraRewards[player].OfType<KnowledgeUpgradeReward>().Last();
                    Check("战后可选知识升级奖励支持保存", MegaCrit.Sts2.Core.Rewards.Reward.FromSerializable(reward.ToSerializable(), player)
                        is KnowledgeUpgradeReward, true);
                    selection.Preferred = first;
                    Check("选择知识牌后领取奖励", await reward.SelectUnsynchronized(), true);
                    Check("只升级选中的知识牌", first.IsUpgraded && !second.IsUpgraded, true);
                    selection.Preferred = null;
                    Check("普通牌保留原版本", plain.IsUpgraded, false);
                }
                finally { await CardPileCmd.RemoveFromDeck(cards.Where(player.Deck.Cards.Contains).ToArray(), showPreview: false); }
                break;
            }
            case "U_CARD_286":
            {
                await Play(source);
                var attack = await Add("JB01");
                var enemy = _enemies[0];
                int hp = enemy.CurrentHp;
                await Play(attack);
                Check("首次攻击按原伤害结算", hp - enemy.CurrentHp, 6);
                Check("第一次攻击后获得等量临时力量", player.Creature.GetPower<StrengthPower>()?.Amount, 6);
                hp = enemy.CurrentHp;
                await Play(await Add("JB01"));
                Check("本回合后续攻击享有力量", hp - enemy.CurrentHp, 12);
                Check("同回合第二次攻击不追加力量", player.Creature.GetPower<StrengthPower>()?.Amount, 6);
                var strength = player.Creature.GetPower<JunnaPositionStrengthPower>();
                Check("使用原生临时力量结算", strength != null, true);
                if (strength != null)
                    await strength.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
                Check("临时力量在回合结束移除", player.Creature.GetPower<StrengthPower>()?.Amount ?? 0, 0);
                player.PlayerCombatState!.IncrementTurnNumber();
                await Play(await Add("JB01"));
                Check("下回合首次攻击再次获得力量", player.Creature.GetPower<StrengthPower>()?.Amount, 6);
                break;
            }
            case "U_CARD_287":
            {
                var arrow = await Add("JB03");
                await Play(arrow);
                int remaining = ArrowCombat.Find(arrow)!.Remaining;
                int delay = upgraded ? 1 : 2;
                await Play(source);
                Check("装上能力时立即延长在途飞矢", ArrowCombat.Find(arrow)?.Remaining, remaining + delay);
                var power = player.Creature.GetPower<JunnaPowerU_CARD_287>();
                Check("能力提示显示实时延长回合数", power?.DisplayAmount, delay);
                var fresh = await Add("JB03");
                await Play(fresh);
                Check("随后打出的飞矢初始回合数加值", ArrowCombat.Find(fresh)?.Remaining, HandArrow.Turns(fresh) + delay);
                var enemy = _enemies[0];
                int hp = enemy.CurrentHp;
                await Play(await Add("JB01"));
                Check("攻击伤害翻倍", hp - enemy.CurrentHp, 12);
                hp = enemy.CurrentHp;
                await TestGameApi.Damage(_context, enemy, 3, ValueProp.Unpowered, player.Creature);
                Check("固定伤害保持原值", hp - enemy.CurrentHp, 3);
                player.PlayerCombatState!.IncrementTurnNumber();
                if (power != null) await power.AfterPlayerTurnStart(_context, player);
                Check("回合开始不会再增加飞矢回合数", ArrowCombat.Find(arrow)?.Remaining, remaining + delay);
                var hooks = ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>());
                await hooks.AfterPlayerTurnStartLate(_context, player);
                Check("飞矢继续按正常规则推进", ArrowCombat.Find(arrow)?.Remaining, remaining + delay - 1);
                break;
            }
            case "U_CARD_288":
                await CheckReturningShine();
                break;
            case "U_CARD_181":
            {
                await Play(source);
                Check("飞矢自身出牌保留六回合", ArrowCombat.Find(source)?.Remaining, 6);
                await Play(await Add("JB02"));
                Check("一费牌不加速", ArrowCombat.Find(source)?.Remaining, 6);
                var free = await Add("JB02");
                CostChanges.SetFixed(free, 0);
                await Play(free);
                Check("零费牌加速一回合", ArrowCombat.Find(source)?.Remaining, 5);
                int before = _enemies[0].CurrentHp;
                await Finish(source);
                Check("完成造成对应版本的伤害", before - _enemies[0].CurrentHp, upgraded ? 60 : 50);
                break;
            }
            case "U_CARD_240":
            {
                await Play(source);
                var hp = _enemies.Select(enemy => enemy.CurrentHp).ToArray();
                await Play(await Add("JB02"));
                Check("普通牌不触发", _enemies.Select(enemy => enemy.CurrentHp).SequenceEqual(hp), true);
                await Play(await Add("JF13"));
                Check("闪耀牌触发全体伤害", _enemies.Select((enemy, i) => hp[i] - enemy.CurrentHp)
                    .All(damage => damage == (upgraded ? 6 : 4)), true);
                break;
            }
            case "U_CARD_243":
            {
                await Play(source);
                var zeroCost = await Add("JB02");
                CostChanges.SetFixed(zeroCost, 0);
                await Play(zeroCost);
                foreach (var (cost, expected, nextTurn) in new[] { (2, 2, false), (2, 0, false), (1, 1, true) })
                {
                    if (nextTurn) player.PlayerCombatState!.IncrementTurnNumber();
                    var before = _enemies.Select(enemy => enemy.CurrentHp).ToArray();
                    var card = await Add("JB02");
                    CostChanges.SetFixed(card, cost);
                    await Play(card);
                    for (int index = 0; index < _enemies.Length; index++)
                        Check($"本次耗能{cost}时敌人{index}受到耗能差伤害", before[index] - _enemies[index].CurrentHp, expected);
                }
                break;
            }
            case "U_CARD_260":
            {
                CostChanges.SetFixed(source, 4);
                await Play(source);
                Check("重铸耗能高于2时重设为2", CardActions.Cost(source), 2);
                break;
            }
            case "U_CARD_184":
            {
                Check("战斗初始四费", CardActions.Cost(source), 4);
                foreach (var (cost, remaining) in new[] { (0, 3), (1, 2), (0, 2), (2, 1), (3, 0), (4, 0) })
                {
                    var card = await Add("JB02");
                    CostChanges.SetFixed(card, cost);
                    await Play(card);
                    Check($"打出{cost}费后牌面耗能", CardActions.Cost(source), remaining);
                }
                break;
            }
        }
    }

    private async Task CheckHuntingRevue()
    {
        await ClearEffects();
        var marked = _enemies[0];
        var other = _enemies[1];
        foreach (var power in marked.Powers.ToArray()) await PowerCmd.Remove(power);
        var retired = CardCatalog.Model("U_CARD_036");
        Check("拔去獠牙保留旧模型且退出图鉴与奖励", !retired.ShouldShowInCardLibrary &&
            !CardCatalog.IsRewardCard(retired) && !retired.CanBeGeneratedInCombat, true);

        Task<bool> PlayAt(CardModel card, Creature target)
            => TestGameApi.PaidPlay(_context, card, target);
        void CheckDebuffs(string step, int amount)
        {
            Check(step + "易伤", marked.GetPower<VulnerablePower>()?.Amount ?? 0, amount);
            Check(step + "虚弱", marked.GetPower<WeakPower>()?.Amount ?? 0, amount);
        }

        var oldArrow = await Add("JB03");
        await PlayAt(oldArrow, marked);
        var source = await Add(Id, upgrade: upgraded);
        int hp = marked.CurrentHp;
        Check("狩猎的Revue打出", await PlayAt(source, marked), true);
        Check("攻击伤害", hp - marked.CurrentHp, upgraded ? 10 : 7);
        Check("狩猎的Revue消耗", source.Pile?.Type, PileType.Exhaust);
        Check("目标保留一份标记", marked.Powers.OfType<JunnaHuntingRevuePower>().Sum(power => power.Amount), 1);
        CheckDebuffs("已有飞矢不补触发", 0);

        await ArrowCombat.Accelerate(_context, ArrowCombat.Find(oldArrow)!, 0);
        var groupArrow = await Add("JA58");
        await Play(groupArrow);
        CheckDebuffs("全体飞矢布置时对标记目标触发一次", 1);
        var otherArrow = await Add("JB03");
        await PlayAt(otherArrow, other);
        CheckDebuffs("单体飞矢指定其他敌人时不触发", 1);
        await PlayAt(await Add("JB03"), marked);
        CheckDebuffs("新锁定触发一次", 2);
        Check("其他目标没有易伤和虚弱", !other.HasPower<VulnerablePower>() && !other.HasPower<WeakPower>(), true);

        await PlayAt(await Add(Id), marked);
        Check("同一玩家的第二份标记独立生效", marked.Powers.OfType<JunnaHuntingRevuePower>().Sum(power => power.Amount), 2);
        await PlayAt(await Add("JK37B"), marked);
        Check("囚禁让其他飞矢改锁目标", ArrowCombat.Find(otherArrow)?.Target == marked, true);
        CheckDebuffs("只给刚改锁的飞矢叠加两份", 4);
        await PlayAt(await Add("JK37B"), marked);
        CheckDebuffs("囚禁连续指定同一目标", 4);
        await PlayAt(await Add(Id), other);
        await ArrowCombat.CopyAll(_context, player);
        CheckDebuffs("三张单体和一张全体飞矢复制各触发两份", 12);
        Check("全体复制对第二名标记敌人触发一份易伤", other.GetPower<VulnerablePower>()?.Amount, 1);
        Check("全体复制对第二名标记敌人触发一份虚弱", other.GetPower<WeakPower>()?.Amount, 1);
        await Finish(groupArrow);
        CheckDebuffs("全体飞矢到期只结算牌面三层减益", 15);
    }

    private async Task CheckLightTheWay()
    {
        await ClearEffects();
        var state = player.PlayerCombatState!;
        var creature = player.Creature;
        var source = await Add(Id, upgrade: upgraded);
        var low = await Add("JB02");
        var first = await Add("JA53");
        var second = await Add("U_CARD_033");
        var x = await Add("JA82");

        state.Energy = 3;
        int hp = _enemies[0].CurrentHp;
        Check("以光开路成功打出", await Play(source), true);
        Check("造成对应版本的伤害", hp - _enemies[0].CurrentHp, upgraded ? 14 : 10);
        Check("以光开路支付2点能量", state.Energy, 1);
        Check("1费牌保持原价", CardActions.Cost(low), 1);
        Check("2费牌显示0费", CardActions.Cost(first), 0);
        Check("3费牌显示0费", CardActions.Cost(second), 0);
        Check("X费保持X费", x.EnergyCost.CostsX, true);
        Check("1费牌正常打出", await Play(low), true);
        Check("零能量时打出X费牌", await Play(x), true);
        Check("低费和X费没有消耗效果", creature.GetPower<JunnaLightTheWayPower>()?.Amount, 1);

        Check("零能量时可以免费打出备箭", await Play(first), true);
        Check("备箭未消耗能量", state.Energy, 0);
        Check("减费用完移除状态", creature.GetPower<JunnaLightTheWayPower>() == null, true);
        Check("其余高费牌恢复原价", CardActions.Cost(second), 3);
        Check("打过的备箭恢复原价", CardActions.Cost(first), 2);

        state.Energy = 2;
        await Play(await Add(Id));
        var unused = creature.GetPower<JunnaLightTheWayPower>();
        Check("重新获得一次减费", unused?.Amount, 1);
        if (unused == null) return;
        await unused.AfterSideTurnEnd(_context, CombatSide.Player, [creature]);
        Check("回合结束移除未用的效果", creature.GetPower<JunnaLightTheWayPower>() == null, true);
        Check("回合结束恢复高费牌原价", CardActions.Cost(second), 3);
    }

    private async Task CheckTheStarKnows()
    {
        await ClearEffects();
        var state = player.PlayerCombatState!;
        state.Energy = 4;
        await Play(await Add(Id, upgrade: upgraded));
        Check("能力按基础或升级费用打出", state.Energy, upgraded ? 4 : 3);
        var power = player.Creature.GetPower<JunnaPowerU_CARD_206>()!;
        Check("初始能量层数", power.Amount, 1);
        Check("初始知识牌倒计数", power.DynamicVars["CardsLeft"].IntValue, 3);

        var nonKnowledge = await Add("JB02");
        CostChanges.SetFixed(nonKnowledge, 0);
        await Play(nonKnowledge);
        var knowledge = await Add("JK49B");
        CostChanges.SetFixed(knowledge, 1);
        await Play(knowledge);
        Check("有费知识也计数", state.Energy, upgraded ? 3 : 2);

        async Task PlayFreeKnowledge()
        {
            var card = await Add("JK49B");
            CostChanges.SetFixed(card, 0);
            Check("零费知识成功打出", await Play(card), true);
        }

        await PlayFreeKnowledge();
        Check("两张知识尚未返能", state.Energy, upgraded ? 3 : 2);
        state.IncrementTurnNumber();
        await PlayFreeKnowledge();
        Check("跨回合第三张知识返能", state.Energy, upgraded ? 4 : 3);
        await PlayFreeKnowledge();
        await Play(await Add(Id, upgrade: true));
        Check("能力叠加返还能量", power.Amount, 2);
        Check("叠层保留已有知识进度", power.DynamicVars["CardsLeft"].IntValue, 2);
        await PlayFreeKnowledge();
        Check("零费能力牌不计为知识", state.Energy, upgraded ? 4 : 3);
        var powerNode = NCombatRoom.Instance!.FindChildren("*", "", true, false).OfType<NPower>()
            .Single(node => node.Model == power);
        Check("Power同时显示能量与剩余知识牌数", powerNode.GetNode<MegaLabel>("%AmountLabel").Text, "2 · 1");
        await PlayFreeKnowledge();
        Check("触发时一次返还叠加后的能量", state.Energy, upgraded ? 6 : 5);
        Check("触发后图标倒计数重置", powerNode.GetNode<MegaLabel>("%AmountLabel").Text, "2 · 3");
        await PlayFreeKnowledge();
        Check("全部层数共享一个倒计数", state.Energy, upgraded ? 6 : 5);
    }

    private async Task CheckCreateOneself()
    {
        await ClearEffects();
        var before = player.Deck.Cards.ToArray();
        var defenses = before.OfType<JunnaDefend>().ToDictionary(card => card, card => card.ToSerializable());
        var added = player.RunState.CreateCard(CardCatalog.Model(Id), player);
        if (upgraded) { added.UpgradeInternal(); added.FinalizeUpgradeInternal(); }
        try
        {
            await CardPileCmd.Add(added, PileType.Deck, skipVisuals: true);
            Check("永久牌组取得创造自我", player.Deck.Cards.Contains(added), true);
            var removed = before.Except(player.Deck.Cards).ToArray();
            Check("永久取得只移除一张防御", removed.Length, defenses.Count == 0 ? 0 : 1);
            Check("其余牌保持原顺序", player.Deck.Cards.Where(card => card != added)
                .SequenceEqual(before.Except(removed)), true);
            Check("移除的对象是基础或升级防御", removed.All(card => card is JunnaDefend), true);

            await Play(await Add(Id, upgrade: upgraded));
            Check("打出创造自我获得对应版本格挡", player.Creature.Block, upgraded ? 9 : 6);
            Check("战斗临时生成和打出不移除防御", before.Except(player.Deck.Cards).Count(), removed.Length);
        }
        finally
        {
            if (player.Deck.Cards.Contains(added)) await CardPileCmd.RemoveFromDeck(added, showPreview: false);
            foreach (var (removed, saved) in defenses)
                if (!player.Deck.Cards.Contains(removed))
                    await CardPileCmd.Add(player.RunState.LoadCard(saved, player), PileType.Deck, skipVisuals: true);
        }
    }

    private async Task CheckSparring()
    {
        var restricted = new[] { "U_CARD_179", "U_CARD_185", "U_CARD_008", "U_CARD_214", "JK127" }
            .Select(CardCatalog.Model).ToArray();
        var reserved = new[] { "U_CARD_187", "U_CARD_188" }.Select(CardCatalog.Model).ToArray();
        var controls = new[] { "JA145", "U_CARD_186" }.Select(CardCatalog.Model).ToArray();
        var generated = CardFactory.FilterForCombat(restricted.Concat(reserved).Concat(controls)).ToArray();
        Check("战斗生成限制同步到卡池定义",
            CardCatalog.Cards.Where(card => card.NoCombatGeneration).Select(card => card.ModelId)
                .ToHashSet().SetEquals(restricted.Select(card => card.Id.Entry)), true);
        Check("备用流星牌退出卡库及普通奖励池", reserved.All(card => !card.ShouldShowInCardLibrary && !CardCatalog.IsRewardCard(card)), true);
        Check("原生战斗生成只保留合法牌", generated.SequenceEqual(controls), true);
        var allowsKnowledgeGrant = AccessTools.Method(typeof(CardCatalog), "CanGenerateAsKnowledgeMember").CreateDelegate<Func<CardModel, bool>>();
        Check("战斗中的知识附带发放排除限制牌", restricted.All(card => !allowsKnowledgeGrant(card)), true);
        Check("永久收益牌仍可进入普通奖励池", restricted.Take(4).All(CardCatalog.IsRewardCard), true);

        await CheckFriendsOnShineDepletion(9, upgraded ? 2 : 1);
    }

    private async Task CheckFriendsOnShineDepletion(int maximum, int expected)
    {
        await ClearEffects();
        using var single = KnowledgeCombat.SingleCard();
        var source = await Add(Id, upgrade: upgraded);
        var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
        await CardPileCmd.Add(permanent, PileType.Deck, skipVisuals: true);
        var before = player.Deck.Cards.ToArray();
        try
        {
            source.DeckVersion = permanent;
            Shine.SetState(permanent, 1, maximum);
            Shine.SetState(source, 1, maximum);
            await Play(source);
            var rewards = player.Deck.Cards.Except(before).ToArray();
            Check("耗尽获得对应数量的永久朋友", rewards.Length, expected);
            Check("朋友保留基础版", rewards.All(card => CardCatalog.DesignId(card) == "U_CARD_008B" && !card.IsUpgraded), true);
            Check("耗尽后移除原牌", player.Deck.Cards.Contains(permanent), false);
        }
        finally
        {
            await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Except(before).ToArray(), showPreview: false);
            if (player.Deck.Cards.Contains(permanent)) await CardPileCmd.RemoveFromDeck([permanent], showPreview: false);
        }
    }

    private async Task CheckDeployedMeteorUpgrade()
    {
        await ClearEffects();
        async Task<CatalogCard> DeployMeteor()
        {
            var meteor = (CatalogCard)await Add("JA81B");
            meteor.SetGeneratedDamage(13);
            await Play(meteor);
            return meteor;
        }

        var fresh = await DeployMeteor();
        await Play(await Add("U_CARD_347", upgrade: upgraded));
        Check("栖木升级后剩余两回合立即减为一回合", ArrowCombat.Find(fresh)?.Remaining, 1);
        await CardUpgrades.Upgrade(fresh, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
        Check("已经升级的流星不再扣回合", ArrowCombat.Find(fresh)?.Remaining, 1);
        await Finish(fresh);

        var waiting = new[] { await DeployMeteor(), await DeployMeteor() };
        foreach (var meteor in waiting)
            await ArrowCombat.Accelerate(_context, ArrowCombat.Find(meteor)!, 1);
        int hp = _enemies[0].CurrentHp;
        await Play(await Add("U_CARD_347", upgrade: upgraded));
        int completed = upgraded ? 2 : 1;
        Check("一回合的流星升级即命中并消耗", waiting.Count(card =>
            card.IsUpgraded && ArrowCombat.Find(card) == null && card.Pile?.Type == PileType.Exhaust), completed);
        Check("未选中的流星保留剩余一回合", waiting.Count(card =>
            !card.IsUpgraded && ArrowCombat.Find(card)?.Remaining == 1), waiting.Length - completed);
        Check("升级到期只结算每张流星记录的伤害", hp - _enemies[0].CurrentHp, completed * 13);
    }

    private async Task CheckMeteorSupport()
    {
        await ClearEffects();
        var prior = (CatalogCard)await Add("JA81B");
        prior.SetGeneratedDamage(20);
        await Play(prior);
        var ordinary = await Add("JB03");
        await Play(ordinary);
        await Play(await Add(Id, upgrade: upgraded));

        if (Id == "U_CARD_188")
        {
            Check("已有流星倒计时不变", ArrowCombat.Find(prior)?.Remaining, 2);
            var power = player.Creature.GetPower<JunnaPowerU_CARD_188>()!;
            int flashes = 0;
            power.Flashed += CountFlash;
            var next = (CatalogCard)await Add("JA81B");
            next.SetGeneratedDamage(20);
            await Play(next);
            Check("后续流星加速一回合", ArrowCombat.Find(next)?.Remaining, 1);
            Check("新流星加速时闪光一次", flashes, 1);
            int flashesBeforeOrdinaryArrow = flashes;
            var anotherArrow = await Add("JB03");
            await Play(anotherArrow);
            Check("普通飞矢倒计时不变", ArrowCombat.Find(anotherArrow)?.Remaining, 3);
            Check("普通飞矢不触发闪光", flashes - flashesBeforeOrdinaryArrow, 0);

            void CountFlash(PowerModel _) => flashes++;
            int beforeArrow = _enemies.Sum(enemy => enemy.CurrentHp);
            await Finish(anotherArrow);
            Check("普通飞矢伤害不变", beforeArrow - _enemies.Sum(enemy => enemy.CurrentHp), 25);
            foreach (var meteor in new[] { prior, next })
            {
                int before = _enemies.Sum(enemy => enemy.CurrentHp);
                await Finish(meteor);
                Check("新旧流星均获得对应增伤", before - _enemies.Sum(enemy => enemy.CurrentHp), upgraded ? 30 : 25);
            }

            await Play(await Add(Id, upgrade: !upgraded));
            var damagePower = player.Creature.GetPower<JunnaMeteorDamagePower>();
            Check("混叠后加速能力有2层", power.Amount, 2);
            Check("混叠后增伤能力有75层", damagePower?.Amount, 75);
            Check("混叠后加速图标显示2", power.DisplayAmount, 2);
            Check("混叠后增伤图标显示75", damagePower?.DisplayAmount, 75);
            var stackedMeteor = (CatalogCard)await Add("JA81B");
            stackedMeteor.SetGeneratedDamage(20);
            int beforeStacked = _enemies.Sum(enemy => enemy.CurrentHp);
            int flashesBeforeStacked = flashes;
            await Play(stackedMeteor);
            power.Flashed -= CountFlash;
            Check("叠加的2回合加速让新流星立即完成", ArrowCombat.Find(stackedMeteor) == null, true);
            Check("75%增伤让20伤流星造成35伤", beforeStacked - _enemies.Sum(enemy => enemy.CurrentHp), 35);
            Check("叠加回合数只闪光一次", flashes - flashesBeforeStacked, 1);
        }
        else
        {
            await Play(await Add(Id, upgrade: upgraded));
            int amount = upgraded ? 6 : 4;
            var meteors = ArrowCombat.Deployed.Where(arrow => arrow.Card is JunnaCardJA81B).ToArray();
            Check("两次出牌共影响三张实际流星", meteors.Length, 3);
            Check("原流星叠加两次伶俐", prior.Enchantment?.Amount, amount * 2);
            Check("新流星附魔分别叠加", string.Join(",", meteors.Select(arrow => arrow.Card.Enchantment?.Amount).Order()),
                $"{amount},{amount * 2},{amount * 2}");
            Check("普通飞矢保持原附魔", ordinary.Enchantment == null, true);
            Check("附魔在流星完成前不提供格挡", player.Creature.Block, 0);
            await Finish(prior);
            Check("到期结算叠加后的格挡", player.Creature.Block, amount * 2);
        }
    }

    private async Task CheckDreamButton()
    {
        var arrows = ArrowCombat.Deployed.ToArray();
        Check("纽扣实际布置一张而非仅抽牌", arrows.Length, Empty ? 0 : 1);
        if (arrows.Length != 1) return;
        var arrow = arrows[0];
        Check("纽扣部署实际可选原件", _choiceCandidates.Contains(arrow.Card) || AuditObserver.Drawn.Contains(arrow.Card), true);
        if (variant == "normal") Check("手中无其他材料时部署刚抽出的原牌", AuditObserver.Drawn.SingleOrDefault() == arrow.Card, true);
        Check("纽扣保持完整三回合", arrow.Remaining, 3);
        int hp = _enemies[0].CurrentHp;
        int block = player.Creature.Block;
        await ArrowCombat.Accelerate(_context, arrow, 2);
        Check("两步后材料效果仍未结算", arrow.Remaining == 1 && hp == _enemies[0].CurrentHp &&
            block == player.Creature.Block, true);
        await Finish(arrow.Card);
        Check("材料到期才产生原效果", CardCatalog.DesignId(arrow.Card) == "JB02"
            ? player.Creature.Block - block == 5 : hp - _enemies[0].CurrentHp == 6, true);
        Check("材料结算后离开飞矢区", arrow.Card.Pile?.Type, PileType.Discard);
    }

    private async Task CheckCurrentPoolEffects(Selector activeSelector)
    {
        if (Id == "U_CARD_017") await CheckCategoryDraw();
        if (Id == "JK122B") await CheckReadingLinks();
        if (Id is "U_CARD_225" or "U_CARD_226" or "U_CARD_228" or "U_CARD_229") await CheckTeamCard();
        if (IsQuest) await CheckQuestProgress();
        if (Id is "U_CARD_178" or "U_CARD_179" or "U_CARD_181" or "U_CARD_184" or "U_CARD_240" or "U_CARD_243" or "U_CARD_260" or "U_CARD_286" or "U_CARD_287" or "U_CARD_288")
            await CheckNewWorkbenchCards(activeSelector);
        if (Id is "U_CARD_346" or "U_CARD_348")
        {
            var card = _selected!;
            int DiscountTips(CardModel model) => model.HoverTips.OfType<HoverTip>()
                .Count(tip => tip.Title == definition.Name && tip.Description == "直到下次打出前耗能为0");
            Check("向自己打出", _source.TargetType, TargetType.Self);
            var marked = CardActions.All(player).Where(c => DiscountTips(c) > 0).ToArray();
            Check("仅选中的弃牌带有来源提示", marked.Length, Id == "U_CARD_346" ? 1 : upgraded ? 3 : 2);
            Check("标记随弃牌原件生效", marked.All(c => c.Pile?.Type == PileType.Discard && CardActions.Cost(c) == 0), true);
            await CardPileCmd.Add(card, PileType.Hand);
            player.PlayerCombatState!.IncrementTurnNumber();
            Check("减费提示随原牌进入手牌并区分来源", DiscountTips(card), 1);
            int energy = player.PlayerCombatState.Energy;
            await Play(card);
            Check("下次打出不支付能量", player.PlayerCombatState.Energy, energy);
            Check("打出后恢复原费", CardActions.Cost(card), 1);
            Check("打出后清除此牌的减费提示", DiscountTips(card), 0);
            Check("其余选中牌继续显示提示", marked.Where(c => c != card).All(c => DiscountTips(c) == 1), true);
        }
        if (Id == "U_CARD_343")
        {
            await ClearCards();
            var arrow = await Add("JB03");
            await Play(arrow);
            Check("布置时推进唯一的飞矢", ArrowCombat.Find(arrow)?.Remaining, CardCatalog.Get("JB03").Values.Single(v => v.Name == "Turns").Base - 1);
            await Play(await Add(Id, upgrade: !upgraded));
            var power = player.Creature.GetPower<JunnaPowerU_CARD_343>()!;
            string text = power.HoverTips.OfType<HoverTip>().First().Description;
            Check("叠加提示保留每次的加速与触发次数", text.Contains("1") && text.Contains("2") && text.Contains("次"), true);
        }
        if (Id is "U_CARD_344" or "U_CARD_344B")
        {
            await ClearCards();
            await Add("JB02", PileType.Draw);
            bool forte = Id == "U_CARD_344";
            var match = await Add(forte ? "JK49B" : "JK49", PileType.Draw);
            var trigger = await Add(forte ? "JK49" : "JB02");
            if (!forte) CostChanges.SetFixed(trigger, 0);
            AuditObserver.Drawn.Clear();
            await Play(trigger);
            Check("实际耗能触发定向抽取", AuditObserver.Drawn.SequenceEqual([match]), true);
        }
        if (Id == "U_CARD_206") await CheckTheStarKnows();
        if (Id == "U_CARD_320") await CheckArrowExposure();
        if (Id == "JK235") await CheckTextbook();
        if (Id is "JA53" or "JK84") CheckArrowPreparationGroup();
        if (Id == "U_CARD_210") await CheckCreateOneself();
        if (Id == "U_CARD_214") await CheckFriendsOnShineDepletion(1, upgraded ? 4 : 2);
        if (Id == "U_CARD_207") await CheckLightTheWay();
        if (Id == "U_CARD_208") await CheckHuntingRevue();
        if (Id == "U_CARD_185") await CheckSparring();
        if (Id is "U_CARD_187" or "U_CARD_188") await CheckMeteorSupport();
        if (Id == "U_CARD_347") await CheckDeployedMeteorUpgrade();

        if (Id == "U_CARD_044")
        {
            var original = player.Deck.Cards.ToArray();
            var tome = (DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
            tome.AncientCard = CardCatalog.Model(Id).Id;
            await RelicCmd.Obtain(tome, player);
            var added = player.Deck.Cards.Except(original).ToArray();
            Check("火花四溅获得两张实体知识牌", added.Length, 2);
            Check("新取得的成员均为火花四溅", added.All(card => CardCatalog.DesignId(card) == Id && CardCatalog.IsKnowledge(card)), true);
            await CardPileCmd.RemoveFromDeck(added, showPreview: false);
            await RelicCmd.Remove(tome);
        }
        if (Id == "JK37")
        {
            await ClearEffects();
            KnowledgeProgress.ResetCombat();
            var source = await Add(Id, PileType.Draw, upgraded);
            var state = player.PlayerCombatState!;
            int turn = state.TurnNumber;
            var turnProperty = AccessTools.Property(state.GetType(), nameof(state.TurnNumber));
            int hp = _enemies[0].CurrentHp, energy = state.Energy;
            var hooks = ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>());
            try
            {
                // A hook-level opening fixture; native-turn evidence is recorded separately.
                turnProperty.SetValue(state, 1);
                await hooks.BeforeHandDraw(player, _context, player.Creature.CombatState!);
                Check("开局钩子自动布置实际飞矢", ArrowCombat.Find(source)?.Card == source, true);
                Check("开局布置保留完整倒计时", ArrowCombat.Find(source)?.Remaining,
                    upgraded ? definition.Values.Single(v => v.Name == "Turns").Upgraded : definition.Values.Single(v => v.Name == "Turns").Base);
                Check("开局飞矢等待完成才造成伤害", hp - _enemies[0].CurrentHp, 0);
                Check("开局自动打出不支付能量", state.Energy, energy);
                await hooks.BeforeHandDraw(player, _context, player.Creature.CombatState!);
                Check("开局钩子重复调用只布置一次", ArrowCombat.Deployed.Count, 1);
                await Finish(source);
                Check("开局飞矢完成伤害", hp - _enemies[0].CurrentHp, upgraded ? 60 : 50);
                Check("开局飞矢结算后弃置实际牌", source.Pile?.Type, PileType.Discard);
            }
            finally { turnProperty.SetValue(state, turn); }
        }
        if (Id == "JK15")
        {
            await ClearEffects();
            await Play(await Add(Id, upgrade: upgraded));
            Check("回到那一页安装不复制自身", player.PlayerCombatState!.DrawPile.Cards.Count, 0);
            await Play(await Add("JB01"));
            Check("非知识不触发复制", player.PlayerCombatState.DrawPile.Cards.Count, 0);
            var trigger = await Add("JK122", upgrade: true);
            await Play(trigger);
            var copy = player.PlayerCombatState.DrawPile.Cards.Single();
            Check("首次知识产生独立实际副本", copy != trigger && copy.Id == trigger.Id && copy.IsUpgraded, true);
            await Play(await Add("JK49B"));
            Check("同回合只复制一次", player.PlayerCombatState.DrawPile.Cards.Count, 1);
            player.PlayerCombatState.IncrementTurnNumber();
            await Play(await Add("JK49B"));
            Check("下一回合恢复首次复制", player.PlayerCombatState.DrawPile.Cards.Count, 2);
        }
        if (Id == "JK254")
        {
            await ClearEffects();
            await Play(await Add(Id, upgrade: upgraded));
            var partner = await Add("JK11B"); partner.EnergyCost.SetThisCombat(2);
            var inDraw = await Add("JK11B", PileType.Draw);
            var ordinary = await Add("JB01");
            await Play(await Add("JK11"));
            Check("融会贯通关联手牌归零", CardActions.Cost(partner), 0);
            Check("融会贯通无关手牌保持费用", CardActions.Cost(ordinary), 1);
            Check("融会贯通不影响抽牌堆", CardActions.Cost(inDraw), 1);
            int energy = player.PlayerCombatState!.Energy;
            await Play(partner);
            Check("关联牌下次实际零费", player.PlayerCombatState.Energy, energy);
            Check("下次打出后恢复战斗费用", CardActions.Cost(partner), 2);
        }
        if (Id == "JK127")
        {
            await ClearEffects();
            KnowledgeProgress.ResetCombat();
            var target = player.RunState.CreateCard(CardCatalog.Model("JK122"), player);
            target.UpgradeInternal(); target.FinalizeUpgradeInternal();
            using var single = KnowledgeCombat.SingleCard();
            await CardPileCmd.Add(target, PileType.Deck, skipVisuals: true);
            var selection = (Selector)TestGameApi.GetSelector(player)!;
            selection.Preferred = target;
            var beforeCards = player.Deck.Cards.ToHashSet();
            int before = beforeCards.Count;
            await Play(await Add(Id, upgrade: upgraded));
            Check("铭刻安装时不永久发牌", player.Deck.Cards.Count, before);
            var room = new CombatRoom((CombatState)player.Creature.CombatState!);
            var power = player.Creature.Powers.OfType<JunnaPowerJK127>().Single();
            await power.AfterCombatEnd(room);
            var rewards = room.ExtraRewards[player].OfType<KnowledgeCopyReward>().ToArray();
            Check("战斗结束登记一项可选知识复制奖励", rewards.Length, 1);
            Check("领取前没有复制知识", player.Deck.Cards.Count, before);
            var reward = rewards.Single();
            Check("铭刻基础和升级均最多复制一张", reward.Maximum, 1);
            Check("选择已升级知识并领取", await reward.SelectUnsynchronized(), true);
            var added = player.Deck.Cards.Where(c => !beforeCards.Contains(c)).ToArray();
            Check("铭刻领取后单独复制一张知识", added.Length, 1);
            Check("铭刻复制保留升级及独立对象", added.SingleOrDefault() is { } copy && copy != target && copy.Id == target.Id && copy.IsUpgraded, true);
            await reward.SelectUnsynchronized();
            Check("重复领取已结算奖励不会复制", player.Deck.Cards.Count, before + 1);
            selection.Preferred = null;
        }
        if (Id == "U_CARD_012")
        {
            await ClearEffects();
            var deployed = await Add(Id, upgrade: upgraded);
            await Play(deployed);
            var deployment = ArrowCombat.Find(deployed)!;
            var target = deployment.Target;
            int remaining = deployment.Remaining;
            var followers = new List<CardModel> { deployed };
            foreach (var pile in new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust })
                followers.Add(await Add(Id, pile, upgraded));
            await Play(await Add("JA38"));
            Check("布置中的追逐保留原本的部署", ReferenceEquals(ArrowCombat.Find(deployed), deployment), true);
            Check("布置中的追逐保留目标和倒计时", deployment.Target == target && deployment.Remaining == remaining, true);
            Check("追逐自动打出其他牌区的实际对象", followers.Skip(1).All(c => ArrowCombat.Find(c)?.Remaining == 1), true);
            Check("追逐无递归重复布置", ArrowCombat.Deployed.Count, 6);
            int hp = _enemies[0].CurrentHp;
            int damage = deployed.DynamicVars.Damage.IntValue;
            await Finish(followers[0]);
            Check("追逐完成只造成一次本牌伤害", hp - _enemies[0].CurrentHp, damage);
            Check("追逐完成不再次触发自动打出", ArrowCombat.Deployed.Count, 5);
        }
        if (Id == "U_CARD_013")
        {
            await ClearEffects();
            await Play(await Add(Id, upgrade: upgraded));
            async Task<int> Damage()
            {
                int hp = player.Creature.CurrentHp;
                await TestGameApi.Damage(_context, player.Creature, 10, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, _enemies[0]);
                return hp - player.Creature.CurrentHp;
            }
            Check("牢笼没有飞矢目标时无减伤", await Damage(), 10);
            var first = await Add("JA38"); await Play(first);
            Check("牢笼动态接纳新飞矢目标", await Damage(), 5);
            var second = await Add("JA38"); await Play(second);
            await Play(await Add(Id, upgrade: upgraded));
            var power = player.Creature.GetPower<JunnaCagedPower>()!;
            Check("重复打出牢笼累加持续回合", power.Amount, 2);
            Check("同目标飞矢及重复牢笼不重复减伤", await Damage(), 5);

            await power.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
            Check("玩家回合结束不扣牢笼层数", power.Amount, 2);
            await power.AfterSideTurnEnd(_context, CombatSide.Enemy, _enemies);
            Check("第一个敌方回合结束扣一层牢笼", player.Creature.GetPower<JunnaCagedPower>()?.Amount, 1);
            Check("牢笼第二回合继续减伤", await Damage(), 5);

            ArrowCombat.Cancel(first); ArrowCombat.Cancel(second);
            Check("飞矢离场动态解除减伤", await Damage(), 10);
            await power.AfterSideTurnEnd(_context, CombatSide.Enemy, _enemies);
            Check("第二个敌方回合结束移除牢笼", player.Creature.GetPower<JunnaCagedPower>() == null, true);
        }
        if (Id == "JA205")
        {
            int hp = _enemies[0].CurrentHp;
            await Play(await Add("JB01"));
            Check("沸腾的热情不修改普通攻击", hp - _enemies[0].CurrentHp, 6);
            var arrow = await Add("JA38");
            await Play(arrow);
            hp = _enemies[0].CurrentHp;
            await Finish(arrow);
            Check("沸腾的热情按版本提高飞矢伤害", hp - _enemies[0].CurrentHp, upgraded ? 27 : 22);
            var power = player.Creature.GetPower<JunnaPowerJA205>()!;
            string description = power.HoverTips.OfType<HoverTip>().First().Description;
            Check("沸腾的热情提示显示实际增伤", description.Contains(upgraded ? "50[/blue]%" : "25[/blue]%"), true);
        }
        if (Id == "JK400B")
        {
            var power = player.Creature.Powers.OfType<JunnaPowerJK400B>().Single();
            Check("翱翔在天际安装时不布置流星", ArrowCombat.Deployed.Count, 0);
            for (int turn = 1; turn <= 2; turn++)
            {
                await power.BeforeSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
                Check("结束阶段各打出一张流星 " + turn, ArrowCombat.Deployed.Count, turn);
                player.PlayerCombatState!.IncrementTurnNumber();
            }
            Check("翱翔在天际的流星按版本造成伤害", ArrowCombat.Deployed.All(arrow =>
                CardCatalog.DesignId(arrow.Card) == "JA81B" && arrow.Card.DynamicVars.Damage.BaseValue == (upgraded ? 10 : 8)), true);
        }
        if (Id == "U_CARD_016")
        {
            for (int i = 0; i < 8; i++) await Add("JB01", PileType.Draw);
            foreach (var (trigger, hasShine, expectedDraw) in new[]
                { ("JB01", false, 0), ("JK49B", false, 1), ("JK49B", false, 0),
                    ("JA38", false, 1), ("JB02", true, 1), ("JK49B", false, 1) })
            {
                var card = await Add(trigger);
                if (hasShine) Shine.SetState(card, 2, 3);
                AuditObserver.Drawn.Clear();
                await Play(card);
                Check($"按轮换类别出牌 {trigger} {hasShine}", AuditObserver.Drawn.Count, expectedDraw);
            }
        }
        if (Id == "U_CARD_033")
        {
            int hp = _enemies[0].CurrentHp;
            await Play(await Add("JB01"));
            Check("超常发挥使普通攻击造成三倍伤害", hp - _enemies[0].CurrentHp, 18);
            await Play(await Add(Id, upgrade: upgraded));
            var arrow = await Add("JB03");
            await Play(arrow);
            hp = _enemies[0].CurrentHp;
            await Finish(arrow);
            Check("重复打出后飞矢完成仍造成三倍伤害", hp - _enemies[0].CurrentHp, 75);
            var power = player.Creature.GetPower<JunnaTripleDamagePower>()!;
            await power.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
            hp = _enemies[0].CurrentHp;
            await Play(await Add("JB01"));
            Check("回合结束后恢复普通伤害", hp - _enemies[0].CurrentHp, 6);
        }
        if (Id == "U_CARD_045")
        {
            var state = player.PlayerCombatState!;
            var card = _source;
            int block = player.Creature.Block;
            int energy = state.Energy;
            await CardPileCmd.Add(card, PileType.Hand, skipVisuals: true);
            Check("温柔的星光同回合重打前取消金色边框", card.ShouldGlowGold, false);
            await Play(card);
            Check("温柔的星光同回合重打仍有格挡", player.Creature.Block - block, upgraded ? 4 : 2);
            Check("同一张温柔的星光只在首次返能", state.Energy, energy);
            state.IncrementTurnNumber();
            await CardPileCmd.Add(card, PileType.Hand, skipVisuals: true);
            Check("温柔的星光下回合恢复金色边框", card.ShouldGlowGold, true);
            await Play(card);
            Check("温柔的星光下回合恢复首次返能", state.Energy, energy + 1);
            var material = await Add(Id, upgrade: upgraded);
            Check("本回合尚未打出的温柔的星光显示金色边框", material.ShouldGlowGold, true);
            energy = state.Energy;
            block = player.Creature.Block;
            await HandArrow.Play(_context, material);
            Check("温柔的星光成为三回合飞矢", ArrowCombat.Find(material)?.Remaining, 3);
            Check("首次作为飞矢打出立即返能", state.Energy, energy + 1);
            Check("作为飞矢打出后消耗本回合的金色高亮", material.ShouldGlowGold, false);
            Check("飞矢等待时不获得格挡", player.Creature.Block, block);

            state.IncrementTurnNumber();
            energy = state.Energy;
            await Finish(material);
            Check("飞矢完成时获得格挡", player.Creature.Block - block, upgraded ? 4 : 2);
            Check("跨回合完成飞矢不返能", state.Energy, energy);

            energy = state.Energy;
            await CardPileCmd.Add(material, PileType.Hand, skipVisuals: true);
            Check("跨回合完成飞矢后回手仍显示金色边框", material.ShouldGlowGold, true);
            await Play(material);
            Check("飞矢完成后本回合首次普通打出仍返能", state.Energy, energy + 1);
            energy = state.Energy;
            await CardPileCmd.Add(material, PileType.Hand, skipVisuals: true);
            await HandArrow.Play(_context, material);
            Check("普通打出后同回合转飞矢不重复返能", state.Energy, energy);
            await Finish(material);
            Check("同回合完成飞矢不重复返能", state.Energy, energy);

            var copy = CardCopies.ForCombat(material, player, CardCopyPurpose.TemporaryCopy);
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
            Check("温柔的星光的副本独立显示金色边框", copy.ShouldGlowGold, true);
            await Play(copy);
            Check("温柔的星光的副本独立返能", state.Energy, energy + 1);
        }
        if (Id == "U_CARD_047")
        {
            int hp = _enemies[0].CurrentHp;
            await Play(await Add("JB01"));
            Check("两人的心跳力量作用于后续攻击", hp - _enemies[0].CurrentHp, upgraded ? 16 : 14);
        }
    }
}
