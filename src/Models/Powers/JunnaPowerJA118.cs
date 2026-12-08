using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA118_POWER")]
public sealed class JunnaPowerJA118() : CardGrantPower("JA118")
{
    protected override int StackAmount() => Sum("Block");

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum("Block")))];

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!(CardCatalog.IsArrow(play.Card))) return;
        await Block(grant.V("Block"));
    }
}
