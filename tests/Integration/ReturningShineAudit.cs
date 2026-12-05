using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

internal sealed partial class AuditScenario
{
    private async Task CheckReturningShine()
    {
        using var single = KnowledgeCombat.SingleCard();
        var deckBefore = player.Deck.Cards.ToHashSet();
        var archiveBefore = Shine.GetDepletedCards(player).ToHashSet();
        var pointShot = CardCatalog.Model(Id);
        var independent = CardCatalog.Model("JF13");
        async Task<CardModel> AddPermanent(CardModel canonical, bool upgrade = false)
        {
            var card = player.RunState.CreateCard(canonical, player);
            if (upgrade) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            await CardPileCmd.Add(card, PileType.Deck, skipVisuals: true);
            return card;
        }
        async Task Deplete(CardModel permanent)
        {
            int maximum = Shine.GetState(permanent)!.Maximum;
            Shine.SetState(permanent, 1, maximum);
            var active = player.Creature.CombatState!.CloneCard(permanent);
            active.DeckVersion = permanent;
            Shine.SetState(active, 1, maximum);
            await CardPileCmd.Add(active, PileType.Hand, skipVisuals: true);
            Check("最后一次闪耀正常打出", await Play(active), true);
        }

        try
        {
            var first = await AddPermanent(pointShot, upgraded);
            var other = await AddPermanent(independent);
            var second = await AddPermanent(pointShot, !upgraded);
            await Deplete(first);
            await Deplete(other);
            await Deplete(second);
            var archived = Shine.GetDepletedCards(player).Except(archiveBefore).ToArray();
            var returning = archived.Where(entry => entry.ModelId == pointShot.Id.ToString()).ToArray();
            var neighbor = archived.Single(entry => entry.ModelId == independent.Id.ToString());
            Check("耗尽后两张点射都退出永久牌组", !player.Deck.Cards.Contains(first) &&
                !player.Deck.Cards.Contains(second), true);
            Check("同名耗尽牌有两个独立生命周期", returning.Length == 2 &&
                returning[0].LifecycleId != returning[1].LifecycleId, true);
            var transient = await Add("JB01");
            Check("战斗牌加入手牌不会触发回归", transient.Pile?.Type == PileType.Hand &&
                deckBefore.SetEquals(player.Deck.Cards), true);

            var loaded = Player.FromSerializable(player.ToSerializable());
            Check("存档与读档保留全部耗尽条目标识", Shine.GetDepletedCards(loaded)
                .SequenceEqual(Shine.GetDepletedCards(player)), true);
            var pending = (SavedSpireField<Player, string>)AccessTools.Field(AccessTools.TypeByName("ShoujoKagekiJunna.Combat.ReturningShine"), "Pending").GetValue(null)!;
            Check("读档保留两个点射的待回归记录", (pending.Get(loaded) ?? string.Empty).Split('|').ToHashSet()
                .SetEquals(returning.Select(entry => entry.LifecycleId)), true);
            Check("同一归档只能按标识移除一次", Shine.TryRemoveDepletedCard(loaded, returning[0]) &&
                !Shine.TryRemoveDepletedCard(loaded, returning[0]), true);
            var loadedAgain = Player.FromSerializable(loaded.ToSerializable());
            Check("移除中间一条后再次读档仍保持其他条目标识", Shine.GetDepletedCards(loadedAgain)
                .SequenceEqual(Shine.GetDepletedCards(loaded)), true);

            await AddPermanent(ModelDb.Card<StrikeIronclad>());
            var returned = player.Deck.Cards.Where(card => !deckBefore.Contains(card) && card.Id == pointShot.Id).ToArray();
            Check("下次永久获得卡牌时两张点射均回归", returned.Length, 2);
            Check("回归保留基础和升级并恢复闪耀1", returned.Count(card => card.IsUpgraded) == 1 &&
                returned.All(card => Shine.GetState(card) is { Remaining: 1, Maximum: 1 }), true);
            var remaining = Shine.GetDepletedCards(player);
            Check("只从闪耀耗尽牌堆移除已返还的两个条目", remaining.Contains(neighbor) &&
                !remaining.Intersect(returning).Any() && remaining.Count == archiveBefore.Count + 1, true);
            await AddPermanent(CardCatalog.Model("JB02"));
            Check("再次获得卡牌不会重复返还", player.Deck.Cards.Count(card =>
                !deckBefore.Contains(card) && card.Id == pointShot.Id), 2);

            await Deplete(returned[0]);
            var next = Shine.GetDepletedCards(player).Except(remaining).Single();
            Check("同一张牌再次耗尽获得新标识", !archived.Any(entry => entry.LifecycleId == next.LifecycleId), true);
            await AddPermanent(CardCatalog.Model("JB02"));
            Check("新生命周期仍可独立返还", !Shine.GetDepletedCards(player).Contains(next), true);
        }
        finally
        {
            await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Where(card => !deckBefore.Contains(card)).ToArray(),
                showPreview: false);
        }
    }
}
