using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

internal sealed partial class AuditScenario
{
    private async Task CheckArrowExposure()
    {
        var target = _enemies[0];
        var status = target.GetPower<JunnaArrowExposurePower>()!;
        Check("破绽初始回合数", status.Amount, upgraded ? 3 : 2);
        int hp = target.CurrentHp;
        await Play(await Add(Id, upgrade: !upgraded));
        Check("普通攻击固定10点", hp - target.CurrentHp, 10);
        Check("破绽叠加回合数", status.Amount, 5);

        hp = target.CurrentHp;
        var arrow = await Add("JB03");
        await Play(arrow);
        await Finish(arrow);
        Check("叠加破绽仍只增加50%飞矢伤害", hp - target.CurrentHp, 37);

        var other = _enemies[1];
        hp = other.CurrentHp;
        arrow = await Add("JB03");
        await TestGameApi.PaidPlay(_context, arrow, other);
        await Finish(arrow);
        Check("其他目标不增加飞矢伤害", hp - other.CurrentHp, 25);

        await status.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
        Check("破绽在玩家回合结束时保留", status.Amount, 5);
        for (int remaining = 4; remaining >= 0; remaining--)
        {
            await status.AfterSideTurnEnd(_context, CombatSide.Enemy, _enemies);
            Check($"破绽递减至{remaining}回合", target.GetPower<JunnaArrowExposurePower>()?.Amount ?? 0, remaining);
        }
    }

    private async Task CheckTextbook(Selector selector)
    {
        var status = player.Creature.GetPower<JunnaPowerJK235>()!;
        Check("教科书首次持续一回合", status.Amount, 1);
        await ClearCards();
        await Play(await Add(Id, upgrade: !upgraded));
        Check("教科书叠加持续回合", status.Amount, 2);

        var first = await Add("JB01", PileType.Draw);
        var chosen = await Add("JB02", PileType.Discard);
        var spare = await Add("JB03", PileType.Discard);
        selector.Preferred = chosen;
        selector.PickRequests.Clear();
        AuditObserver.Drawn.Clear();
        await Play(await Add("JA53"));
        Check("打出备箭时先取得现有抽牌堆原件", first.Pile?.Type, PileType.Hand);
        Check("洗牌后可选原本不满足零费条件的牌", chosen.Pile?.Type, PileType.Hand);
        Check("余下一张牌按等量开启选牌", selector.PickRequests.SequenceEqual([(1, 1)]), true);
        Check("教科书选牌没有抽牌事件", AuditObserver.Drawn.Count, 0);
        Check("未选原件继续留在抽牌堆", spare.Pile?.Type, PileType.Draw);

        await ClearCards();
        await Add("JB01", PileType.Draw);
        await Add("JB03", PileType.Draw);
        chosen = await Add("JB02", PileType.Draw);
        selector.Preferred = chosen;
        selector.PickRequests.Clear();
        await Play(await Add("JK82B"));
        Check("普通知识抽牌改为选两张", selector.PickRequests.SequenceEqual([(2, 2)]), true);
        Check("可以选抽牌堆后面的原件", chosen.Pile?.Type, PileType.Hand);
        Check("普通知识选牌没有抽牌事件", AuditObserver.Drawn.Count, 0);

        await ClearCards();
        var top = await Add("JB01", PileType.Draw);
        var next = await Add("JB02", PileType.Draw);
        selector.Preferred = next;
        selector.PickRequests.Clear();
        await Play(await Add("JF13"));
        Check("非知识抽牌照常抽顶牌", AuditObserver.Drawn.SequenceEqual([top]), true);
        Check("非知识抽牌不打开选择", selector.PickRequests.Count, 0);
        Check("未抽牌仍在抽牌堆", next.Pile?.Type, PileType.Draw);

        await status.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
        Check("叠加后回合结束剩一次", status.Amount, 1);
        await status.AfterSideTurnEnd(_context, CombatSide.Player, [player.Creature]);
        Check("教科书到期", player.Creature.HasPower<JunnaPowerJK235>(), false);
    }

    private void CheckArrowPreparationGroup()
    {
        string partner = Id == "JA53" ? "JK84" : "JA53";
        Check("双向关联牌各一张", KnowledgeCombat.Group(_source)?.Members.ToHashSet().SetEquals([(Id, 1), (partner, 1)]), true);
        Check("备箭进入奖励池", CardCatalog.Get("JA53").Pool, true);
        Check("相信我们由关联取得", CardCatalog.Get("JK84").Pool, false);
        if (Id == "JK84") Check("相信我们打出后的原牌去向", _source.Pile?.Type, upgraded ? PileType.Discard : PileType.Exhaust);
    }
}
