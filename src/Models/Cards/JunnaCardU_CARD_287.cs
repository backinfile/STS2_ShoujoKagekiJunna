using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_287")]
public sealed class JunnaCardU_CARD_287() : CatalogCard("U_CARD_287", 3, CardType.Power, CardRarity.Rare, TargetType.None)
{
    internal const string DelayKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DelayKey, 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardGrantPower.Install<JunnaPowerU_CARD_287>(this, context, play);

    protected override void OnUpgrade() => DynamicVars[DelayKey].UpgradeValueBy(-1);
}
