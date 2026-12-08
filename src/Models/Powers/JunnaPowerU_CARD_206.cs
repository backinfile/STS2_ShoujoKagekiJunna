using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_206_POWER")]
public sealed class JunnaPowerU_CARD_206() : CardGrantPower("U_CARD_206")
{
    protected override IEnumerable<string> DescribeGrants() =>
        Groups(g => (Threshold: g.V(JunnaCardU_CARD_206.ThresholdKey), Progress: g.CycleIndex), group =>
                Format(("Threshold", group.Key.Threshold), ("Progress", group.Key.Progress), ("Energy", group.Sum(g => g.V(JunnaCardU_CARD_206.EnergyKey)))));

    protected override string IconId => "ENERGY_RESERVE";

    protected override async Task AfterPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsKnowledge(play.Card)) return;
        int energy = 0;
        foreach (var grant in _grants)
        {
            if (ReferenceEquals(play, grant.InstalledBy)) continue;
            if (++grant.CycleIndex < grant.V(JunnaCardU_CARD_206.ThresholdKey)) continue;
            grant.CycleIndex = 0;
            energy += grant.V(JunnaCardU_CARD_206.EnergyKey);
        }
        if (energy == 0) return;
        Flash();
        await PlayerCmd.GainEnergy(energy, Owner.Player!);
    }
}
