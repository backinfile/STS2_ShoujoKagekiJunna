using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_010")]
public sealed class JunnaCardU_CARD_010() : CatalogCard("U_CARD_010", 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    internal const string DrawCountKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerU_CARD_010>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
