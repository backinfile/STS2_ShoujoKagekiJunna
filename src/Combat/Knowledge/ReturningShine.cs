using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using ShoujoKageki.Core.V1;

namespace ShoujoKagekiJunna.Combat;

internal static class ReturningShine
{
    private static readonly SavedSpireField<Player, string> Pending =
        new(() => "", "JunnaReturningShine");
    private static readonly HashSet<Player> Returning = [];

    internal static void Initialize() => _ = Pending;

    internal static void Record(ShineDepletionContext context)
    {
        var pending = PendingIds(context.Player);
        if (pending.Add(context.LifecycleId)) Pending.Set(context.Player, string.Join('|', pending));
    }

    internal static async Task AfterAcquisition(Player player)
    {
        var pending = PendingIds(player);
        if (pending.Count == 0 || !Returning.Add(player)) return;
        try
        {
            var results = new List<CardPileAddResult>();
            foreach (var entry in Shine.GetDepletedCards(player).Where(entry => pending.Contains(entry.LifecycleId)))
            {
                var card = Shine.Reacquire(player, entry);
                card.Owner = null!;
                player.RunState.AddCard(card, player);
                Shine.SetState(card, 1, 1);
                try
                {
                    var result = await CardPileCmd.Add(card, PileType.Deck);
                    if (result.success) results.Add(result);
                }
                finally
                {
                    if (card.Pile?.Type == PileType.Deck)
                    {
                        pending.Remove(entry.LifecycleId);
                        Pending.Set(player, string.Join('|', pending));
                        Shine.TryRemoveDepletedCard(player, entry);
                    }
                    else if (player.RunState.ContainsCard(card)) player.RunState.RemoveCard(card);
                }
            }
            await CardActions.PreviewAdded(results, PileType.Deck);
        }
        finally { Returning.Remove(player); }
    }

    private static HashSet<string> PendingIds(Player player)
        => (Pending.Get(player) ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
}
