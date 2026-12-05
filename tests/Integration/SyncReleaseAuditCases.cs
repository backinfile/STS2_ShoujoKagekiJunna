using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

internal sealed partial class AuditScenario
{
    private static Player? _teammateWithoutScene;

    // The synthetic teammate has a combat model but no scene node.
    private static bool HasPileVisuals(CardModel card) => card.Owner != _teammateWithoutScene;

    private async Task CheckCategoryDraw()
    {
        for (int mask = 0; mask < 8; mask++)
        {
            await ClearEffects();
            if ((mask & 1) != 0) { await Add("JA38"); await Add("JA38"); }
            if ((mask & 2) != 0) await Add("JK49B");
            if ((mask & 4) != 0) await Add("JF13");
            for (int i = 0; i < 3; i++) await Add("JB02", PileType.Draw);
            AuditObserver.Drawn.Clear();
            int before = _enemies[0].CurrentHp;
            int count = System.Numerics.BitOperations.PopCount((uint)mask);
            var source = await Add("U_CARD_017", upgrade: upgraded);
            Check("类别组合的牌面备注 " + mask,
                source.GetDescriptionForPile(PileType.Hand).Contains($"（抽{count}张牌）"), true);
            await Play(source);
            Check("类别组合伤害 " + mask, before - _enemies[0].CurrentHp, upgraded ? 10 : 7);
            Check("类别组合抽牌 " + mask, AuditObserver.Drawn.Count, count);
        }
    }

    private async Task CheckTeamCard()
    {
        await ClearEffects();
        var combat = (CombatState)player.Creature.CombatState!;
        var teammate = Player.CreateForNewRun(player.Character, player.UnlockState, player.NetId + 1);
        teammate.RunState = player.RunState;
        foreach (var card in teammate.Deck.Cards)
        {
            card.Owner = null!;
            teammate.RunState.AddCard(card, teammate);
        }
        teammate.ResetCombatState();
        combat.AddPlayer(teammate);
        var history = player.RunState.CurrentMapPointHistoryEntry?.PlayerStats;
        var entry = new PlayerMapPointHistoryEntry { PlayerId = teammate.NetId };
        history?.Add(entry);
        using var single = KnowledgeCombat.SingleCard();
        async Task<CardModel> TeammateDraw()
        {
            var card = combat.CreateCard(CardCatalog.Model("JB02"), teammate);
            await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
            return card;
        }
        try
        {
            var source = await Add(Id, upgrade: upgraded);
            switch (Id)
            {
                case "U_CARD_225":
                {
                    var first = await TeammateDraw();
                    var second = await TeammateDraw();
                    var third = await TeammateDraw();
                    var fourth = await TeammateDraw();
                    var visuals = AccessTools.Method(typeof(CardPileCmd), "CreateCardNodeAndUpdateVisuals");
                    var prefix = AccessTools.Method(typeof(AuditScenario), nameof(HasPileVisuals));
                    var harmony = new Harmony("JunnaIntegration.TeammateWithoutScene");
                    harmony.Patch(visuals, prefix: new HarmonyMethod(prefix));
                    _teammateWithoutScene = teammate;
                    try
                    {
                        Check("可选择另一名玩家", await TestGameApi.PaidPlay(_context, source, teammate.Creature), true);
                    }
                    finally
                    {
                        _teammateWithoutScene = null;
                        harmony.Unpatch(visuals, prefix);
                    }
                    Check("部署队友抽牌堆前两张原牌", ArrowCombat.Find(first)?.Remaining == 3 &&
                        ArrowCombat.Find(second)?.Remaining == 3, true);
                    Check("升级额外部署队友第三张原牌", ArrowCombat.Find(third)?.Remaining, upgraded ? 3 : null);
                    Check("保留剩余抽牌堆", fourth.Pile?.Type, PileType.Draw);
                    break;
                }
                case "U_CARD_226":
                {
                    var own = player.Deck.Cards.ToHashSet();
                    var peer = teammate.Deck.Cards.ToHashSet();
                    try
                    {
                        await Play(source);
                        var power = player.Creature.GetPower<JunnaPreciousMemoriesPower>()!;
                        var room = player.RunState.CurrentRoom as CombatRoom ?? throw new InvalidOperationException("Expected a battle room.");
                        await power.AfterCombatVictory(room);
                        Check("战斗胜利时为自己和队友分别添加朋友", player.Deck.Cards.Count(card => !own.Contains(card)
                            && CardCatalog.DesignId(card) == "U_CARD_008B"), 1);
                        Check("队友分别得到一个永久朋友", teammate.Deck.Cards.Count(card => !peer.Contains(card)
                            && CardCatalog.DesignId(card) == "U_CARD_008B"), 1);
                    }
                    finally { await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Where(card => !own.Contains(card)).ToArray(), false); }
                    break;
                }
                case "U_CARD_228":
                {
                    int before = _enemies[0].CurrentHp;
                    await Play(source);
                    Check("伤害统计两名玩家的完整永久牌组", before - _enemies[0].CurrentHp,
                        player.Deck.Cards.Count + teammate.Deck.Cards.Count + (upgraded ? 10 : 0));
                    break;
                }
                case "U_CARD_229":
                {
                    await Play(source);
                    var own = await Add("JB02", PileType.Draw);
                    var peer = await TeammateDraw();
                    await Play(await Add("JB01"));
                    Check("一费出牌不会触发任一玩家抽牌", own.Pile?.Type == PileType.Draw &&
                        peer.Pile?.Type == PileType.Draw, true);
                    var attack = await Add("JB01");
                    CostChanges.SetFixed(attack, 2);
                    await Play(attack);
                    Check("支付两费后所有存活玩家各抽一张", own.Pile?.Type == PileType.Hand &&
                        peer.Pile?.Type == PileType.Hand, true);
                    break;
                }
            }
        }
        finally
        {
            try
            {
                foreach (var card in teammate.PlayerCombatState!.AllCards.ToArray())
                {
                    ArrowCombat.Cancel(card);
                    await CardPileCmd.RemoveFromCombat(card, skipVisuals: true);
                }
                await CardPileCmd.RemoveFromDeck(teammate.Deck.Cards.ToArray(), showPreview: false);
            }
            finally
            {
                combat.RemoveCreature(teammate.Creature);
                history?.Remove(entry);
            }
        }
    }

    private async Task CheckQuestProgress()
    {
        var before = player.Deck.Cards.ToHashSet();
        using var single = KnowledgeCombat.SingleCard();
        async Task<CardModel> AddPermanent(string id)
        {
            var card = player.RunState.CreateCard(CardCatalog.Model(id), player);
            await CardPileCmd.Add(card, PileType.Deck, skipVisuals: true);
            return card;
        }
        try
        {
            int hp = player.Creature.MaxHp;
            var quest = await AddPermanent(Id);
            switch (quest)
            {
                case JunnaCardU_CARD_237:
                    while (quest.Pile?.Type == PileType.Deck && player.Deck.Cards.Count < 25)
                        await AddPermanent("JB01");
                    Check("25张时完成任务并增加5点最大生命", quest.Pile?.Type != PileType.Deck &&
                        player.Creature.MaxHp - hp == 5, true);
                    break;
                case JunnaCardU_CARD_238:
                    var added = await AddPermanent("JB01");
                    await AddPermanent("JB02");
                    Check("两次改动尚未完成任务", quest.Pile?.Type, PileType.Deck);
                    await CardPileCmd.RemoveFromDeck(added, showPreview: false);
                    Check("第三次永久牌组改动完成任务", quest.Pile?.Type == PileType.Deck, false);
                    Check("任务向永久牌组添加5张朋友", player.Deck.Cards.Count(card => !before.Contains(card) &&
                        CardCatalog.DesignId(card) == "U_CARD_008B"), 5);
                    break;
                case JunnaCardU_CARD_239 next:
                    var room = player.RunState.CurrentRoom!;
                    next.FloorAddedToDeck = player.RunState.TotalFloor - 5;
                    await next.BeforeRoomEntered(room);
                    Check("第五个房间尚未转换", next.Pile?.Type, PileType.Deck);
                    next.FloorAddedToDeck--;
                    await next.BeforeRoomEntered(room);
                    Check("第六个房间将任务换成稀有牌", next.Pile?.Type != PileType.Deck &&
                        player.Deck.Cards.Any(card => !before.Contains(card) && card.Rarity == CardRarity.Rare), true);
                    break;
            }
        }
        finally
        {
            await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Where(card => !before.Contains(card)).ToArray(), showPreview: false);
        }
    }
}
