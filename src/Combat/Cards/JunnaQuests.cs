using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

internal static class JunnaQuests
{
    internal static CardModel[] Available() => CardCatalog.Cards
        .Where(card => card.CardType == CardType.Quest).Select(card => CardCatalog.Model(card.Id)).ToArray();

    internal static async Task AfterPermanentAddition(IEnumerable<CardPileAddResult> results)
    {
        var additions = results.Where(result => result.success && result.cardAdded.Pile?.Type == PileType.Deck)
            .Select(result => result.cardAdded).GroupBy(card => card.Owner);
        foreach (var added in additions)
        {
            var player = added.Key;
            int count = player.Deck.Cards.Count;
            var completed = player.Deck.Cards.OfType<JunnaCardU_CARD_237>()
                .Where(quest => count >= quest.RequiredDeckSize).ToArray();
            foreach (var quest in completed)
                await quest.CompleteDeckGoal();

            int addedCount = added.Count();
            foreach (var quest in player.Deck.Cards.OfType<JunnaCardU_CARD_238>()
                         .Where(quest => !added.Contains(quest)).ToArray())
                await quest.CountDeckChanges(addedCount);
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.RemoveFromDeck), [typeof(IReadOnlyList<CardModel>), typeof(bool)])]
    private static class DeckRemovals
    {
        private static void Prefix(IReadOnlyList<CardModel> cards, out (CardModel Card, Player Owner)[] __state)
        {
            __state = cards.Where(card => card.Pile?.Type == PileType.Deck)
                .Select(card => (card, card.Owner)).ToArray();
        }

        private static void Postfix((CardModel Card, Player Owner)[] __state, ref Task __result)
        {
            if (__state.Length != 0) __result = CountAfterRemoval(__result, __state);
        }

        private static async Task CountAfterRemoval(Task removal, (CardModel Card, Player Owner)[] cards)
        {
            await removal;
            foreach (var removed in cards.Where(entry => entry.Card.Pile?.Type != PileType.Deck).GroupBy(entry => entry.Owner))
            {
                int count = removed.Count();
                foreach (var quest in removed.Key.Deck.Cards.OfType<JunnaCardU_CARD_238>().ToArray())
                    await quest.CountDeckChanges(count);
            }
        }
    }
}
