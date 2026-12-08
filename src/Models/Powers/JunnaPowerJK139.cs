using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK139_POWER")]
public sealed class JunnaPowerJK139() : CardGrantPower("JK139")
{
    protected override int StackAmount() => Sum(JunnaCardJK139.EnergyKey);

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJK139.EnergyKey)))];

    protected override async Task TurnStarted(Grant grant, PlayerChoiceContext context)
    {
        Flash();
        await PlayerCmd.GainEnergy(grant.V(JunnaCardJK139.EnergyKey), Owner.Player!);
    }
}
