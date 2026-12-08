using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA80")]
public sealed class JunnaCardJA80() : JunnaArrowCard("JA80", 0, CardRarity.Uncommon, TargetType.Self)
{
    private const string EnergyKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(EnergyKey, 2), new DynamicVar("Turns", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars[EnergyKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars[EnergyKey].UpgradeValueBy(1);
}
