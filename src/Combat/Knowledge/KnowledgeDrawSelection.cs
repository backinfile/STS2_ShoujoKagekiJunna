using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

internal static class KnowledgeDrawSelection
{
    private static readonly AsyncLocal<CardModel?> Current = new();

    private sealed class SourceScope(CardModel? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }

    internal static void Initialize()
        => CoreApi.Get<IModelExecutionScopes>().Register((model, play) =>
        {
            CardModel? previous = Current.Value;
            // An independent power or relic triggered by the card owns its own draw.
            var source = ReferenceEquals(model, play?.Card) ? play?.Card : null;
            if (ReferenceEquals(previous, source)) return null;
            Current.Value = source;
            return new SourceScope(previous);
        });

    internal static CardModel? GetSource(Player player)
        => Current.Value is { } source && source.Owner == player && CardCatalog.IsKnowledge(source)
            && player.Creature.HasPower<JunnaPowerJK235>() ? source : null;

    internal static async Task<CardModel[]> Choose(PlayerChoiceContext context, CardModel source, int count)
    {
        var player = source.Owner;
        var state = player.PlayerCombatState!;
        var moved = new List<CardModel>();
        while (count > 0 && state.Hand.Cards.Count < CardPile.MaxCardsInHand && !CombatManager.Instance.IsOverOrEnding)
        {
            await CardPileCmd.ShuffleIfNecessary(context, player);
            var draw = state.DrawPile;
            int take = Math.Min(count, Math.Min(draw.Cards.Count, CardPile.MaxCardsInHand - state.Hand.Cards.Count));
            if (take <= 0) break;
            var prompt = new LocString("cards", "JUNNA_JK235.selectionScreenPrompt");
            prompt.Add("Cards", take);
            var chosen = (await CardSelectCmd.FromCombatPile(context, draw, player,
                new CardSelectorPrefs(prompt, take), filter: static _ => true)).ToArray();
            if (chosen.Length == 0) break;
            count -= chosen.Length;
            var results = await CardPileCmd.Add(chosen.Where(card => card.Pile == draw), PileType.Hand);
            moved.AddRange(results.Where(result => result.success && result.cardAdded.Pile == state.Hand)
                .Select(result => result.cardAdded));
        }
        return moved.ToArray();
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw),
        [typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool)])]
    private static class ReplaceNativeDraw
    {
        private static bool Prefix(PlayerChoiceContext __0, decimal __1, Player __2, bool __3,
            ref Task<IEnumerable<CardModel>> __result)
        {
            if (__3 || GetSource(__2) is not { } source) return true;
            __result = Select(__0, source, (int)Math.Ceiling(__1));
            return false;
        }

        private static async Task<IEnumerable<CardModel>> Select(PlayerChoiceContext context, CardModel source, int count)
            => await Choose(context, source, count);
    }
}
