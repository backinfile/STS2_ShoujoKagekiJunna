using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaPowerJK235
{
    protected override async Task TurnStarted(Grant grant, PlayerChoiceContext context)
    {
        var combat = Owner.Player!.PlayerCombatState!;
        if (combat.Hand.Cards.Count >= CardPile.MaxCardsInHand) return;
        var cheapest = combat.DiscardPile.Cards.Where(CardActions.HasNumericCost)
            .MinBy(CardActions.Cost);
        if (cheapest == null) return;
        Flash();
        await CardPileCmd.Add(cheapest, PileType.Hand);
    }
}

public sealed partial class JunnaPowerU_CARD_343
{
    protected override string IconId => "JA105";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsArrow(play.Card)) return;
        var arrows = ArrowCombat.WaitingFor(play.Card.Owner).ToArray();
        if (arrows.Length == 0) return;
        Flash();
        var arrow = play.Card.Owner.RunState.Rng.CombatCardSelection.NextItem(arrows)!;
        await ArrowCombat.Accelerate(context, arrow, grant.V("Turns"));
    }
}

public sealed partial class JunnaPowerU_CARD_344
{
    protected override string IconId => "ENERGY_RESERVE";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (play.Resources.EnergyValue < grant.V("TriggerCost")) return;
        Flash();
        await CardActions.DrawMatching(context, play.Card.Owner,
            card => CardActions.HasNumericCost(card) && CardActions.Cost(card) == grant.V("DrawCost"), grant.V("DrawCount"));
    }
}

public sealed partial class JunnaPowerU_CARD_344B
{
    protected override string IconId => "JK139";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.EnergyCost.CostsX || play.Resources.EnergyValue != grant.V("TriggerCost")) return;
        Flash();
        await CardActions.DrawMatching(context, play.Card.Owner,
            card => CardActions.HasNumericCost(card) && CardActions.Cost(card) >= grant.V("DrawCost"), grant.V("DrawCount"));
    }
}
