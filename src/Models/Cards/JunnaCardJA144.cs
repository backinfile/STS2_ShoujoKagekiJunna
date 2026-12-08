using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA144")]
public sealed class JunnaCardJA144() : CatalogCard("JA144", 2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string CardsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJA144>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
