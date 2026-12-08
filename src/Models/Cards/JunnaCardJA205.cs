using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA205")]
public sealed class JunnaCardJA205() : CatalogCard("JA205", 2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string DamagePercentKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DamagePercentKey, 25)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJA205>(this, context, play);
    }

    protected override void OnUpgrade() => DynamicVars[DamagePercentKey].UpgradeValueBy(25);
}
