using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK127_POWER")]
public sealed class JunnaPowerJK127() : CardGrantPower("JK127")
{
    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", _grants.Count), ("Repetition", Repetition(_grants.Count)))];

    public override Task AfterCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
    {
        var player = Owner.Player!;
        foreach (var grant in _grants)
            room.AddExtraReward(player, new KnowledgeCopyReward(player, 1));
        return Task.CompletedTask;
    }
}
