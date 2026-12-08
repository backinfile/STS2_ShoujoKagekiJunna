using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK37C_POWER")]
public sealed class JunnaPowerJK37C() : CardGrantPower("JK37C")
{
    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJK37C.AmountKey)))];

    protected override async Task AfterPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.EnergyCost.CostsX || play.Resources.EnergyValue != 0) return;
        int amount = _grants.Where(grant => !ReferenceEquals(play, grant.InstalledBy)).Sum(grant => grant.V(JunnaCardJK37C.AmountKey));
        if (amount <= 0) return;
        Flash();
        await PowerCmd.Apply<JunnaDistantStarsStrengthPower>(context, Owner, amount, Owner, play.Card);
        await PowerCmd.Apply<JunnaDistantStarsDexterityPower>(context, Owner, amount, Owner, play.Card);
    }
}
