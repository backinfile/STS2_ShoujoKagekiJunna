using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK37C")]
public sealed class JunnaCardJK37C() : CatalogCard("JK37C", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string AmountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 0), new DynamicVar(AmountKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJK37C>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
