using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA105_POWER")]
public sealed class JunnaPowerJA105() : CardGrantPower("JA105")
{
    protected override int StackAmount() => Sum(JunnaCardJA105.TurnsKey);

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJA105.TurnsKey)))];

    internal bool MakesArrowsExhaust => _grants.Count > 0;
    internal int AccelerationTurns => _grants.Sum(grant => Math.Max(0, grant.V(JunnaCardJA105.TurnsKey)));

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsArrow(play.Card) || ArrowCombat.Find(play.Card) is not { } accelerated) return;
        Flash();
        await ArrowCombat.Accelerate(context, accelerated, grant.V(JunnaCardJA105.TurnsKey));
    }
}
