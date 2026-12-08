using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_344B_POWER")]
public sealed class JunnaPowerU_CARD_344B() : CardGrantPower("U_CARD_344B")
{
    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", _grants.Count))];

    protected override string IconId => "JK139";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.EnergyCost.CostsX || play.Resources.EnergyValue != grant.V(JunnaCardU_CARD_344B.TriggerCostKey)) return;
        Flash();
        await CardActions.DrawMatching(context, play.Card.Owner,
            card => CardActions.HasNumericCost(card) && CardActions.Cost(card) >= grant.V(JunnaCardU_CARD_344B.DrawCostKey), grant.V(JunnaCardU_CARD_344B.DrawCountKey));
    }
}
