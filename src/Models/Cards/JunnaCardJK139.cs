using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK139")]
public sealed class JunnaCardJK139() : CatalogCard("JK139", 3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;

    internal const string EnergyKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(EnergyKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJK139>(this, context, play);
    }

    protected override void OnUpgrade() => DynamicVars[EnergyKey].UpgradeValueBy(1);
}
