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
        Check("普通攻击固定8点", hp - target.CurrentHp, 8);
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

    private async Task CheckTextbook()
    {
        var status = player.Creature.GetPower<JunnaPowerJK235>()!;
        await ClearCards();
        var dear = await Add("JK49", PileType.Discard);
        var cheapest = await Add("JB02", PileType.Discard, upgrade: true);
        var zero = await Add("JK49B", PileType.Discard);
        await status.AfterPlayerTurnStart(_context, player);
        Check("先取零费原牌", zero.Pile?.Type, PileType.Hand);
        Check("其他弃牌保留", dear.Pile?.Type == PileType.Discard && cheapest.Pile?.Type == PileType.Discard, true);
        await status.AfterPlayerTurnStart(_context, player);
        Check("下一回合取剩余最低费升级牌", cheapest.Pile?.Type == PileType.Hand && cheapest.IsUpgraded, true);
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
