using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK260")]
public sealed class JunnaCardJK260() : CatalogCard("JK260", 2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    internal const string AmountKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(AmountKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJK260>(this, context, play);
    }

    protected override void OnUpgrade() => DynamicVars[AmountKey].UpgradeValueBy(1);
}
