using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK400B_POWER")]
public sealed class JunnaPowerJK400B() : CardGrantPower("JK400B")
{
    protected override IEnumerable<string> DescribeGrants() =>
        Groups(g => Math.Max(0, g.V("Damage")),
                group => Format(("Damage", group.Key), ("Repeat", group.Sum(g => g.BaseHits))));

    protected override string IconId => "JZ05";

    protected override Task TurnEnding(Grant grant, PlayerChoiceContext context)
    {
        Flash();
        return CardActions.Fly(context, Owner.Player!, grant.V("Damage"));
    }
}
