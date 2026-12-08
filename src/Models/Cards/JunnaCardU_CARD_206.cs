using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_206")]
public sealed class JunnaCardU_CARD_206() : CatalogCard("U_CARD_206", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string ThresholdKey = "N0";
    internal const string EnergyKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(ThresholdKey, 3), new DynamicVar(EnergyKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerU_CARD_206>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
