using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_343_POWER")]
public sealed class JunnaPowerU_CARD_343() : CardGrantPower("U_CARD_343")
{
    protected override IEnumerable<string> DescribeGrants() =>
        Groups(g => g.V(JunnaCardU_CARD_343.TurnsKey), group => Format(("Turns", group.Key), ("Repetition", Repetition(group.Count()))));

    protected override string IconId => "JA105";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsArrow(play.Card)) return;
        var arrows = ArrowCombat.WaitingFor(play.Card.Owner).ToArray();
        if (arrows.Length == 0) return;
        Flash();
        var arrow = play.Card.Owner.RunState.Rng.CombatCardSelection.NextItem(arrows)!;
        await ArrowCombat.Accelerate(context, arrow, grant.V(JunnaCardU_CARD_343.TurnsKey));
    }
}
