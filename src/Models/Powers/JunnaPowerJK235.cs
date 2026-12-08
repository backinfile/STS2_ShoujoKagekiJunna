using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK235_POWER")]
public sealed class JunnaPowerJK235() : CatalogPower("JK235")
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        var combat = player.PlayerCombatState!;
        for (int i = 0; i < Amount && combat.Hand.Cards.Count < CardPile.MaxCardsInHand; i++)
        {
            var cheapest = combat.DiscardPile.Cards.Where(CardActions.HasNumericCost).MinBy(CardActions.Cost);
            if (cheapest == null) break;
            Flash();
            await CardPileCmd.Add(cheapest, PileType.Hand);
        }
    }
}
