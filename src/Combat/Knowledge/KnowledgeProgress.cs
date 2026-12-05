using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

internal interface ICombatOpeningCard
{
    Task PlayAtCombatOpening(PlayerChoiceContext context);
}

/// <summary>Permanent card progress and run rewards use BaseLib's saved fields.</summary>
public static partial class KnowledgeProgress
{
    private static readonly SavedSpireField<Player, int> OpeningInsights = new(() => 0, "JunnaOpeningInsights");
    private static readonly HashSet<Player> Opened = [];
    private static readonly Dictionary<Player, int> StoryRewards = [];
    public static void Initialize()
    {
        _ = LegacyDepletedPartners;
        ReturningShine.Initialize();
    }
    public static async Task Depleted(CatalogCard card, ShineDepletionContext context)
    {
        if (context.PermanentCard == null) return;
        await card.OnPermanentShineDepleted(context);
    }

    public static async Task Acquired(CardModel card)
    {
        if (card.Pile?.Type != PileType.Deck) return;
        await ReturningShine.AfterAcquisition(card.Owner);
        if (card is not JunnaCard) return;

        if (Shine.GetState(card) is { Temporary: true } state)
            Shine.SetState(card, state.Remaining, state.Maximum);
        if (card is JunnaCardU_CARD_210 creation)
            await creation.RemoveDefend();
    }
    public static void RegisterStory(Player player) => StoryRewards[player] = checked(StoryRewards.GetValueOrDefault(player) + 1);
    public static async Task WonCombat()
    {
        var stories = StoryRewards.ToArray();
        StoryRewards.Clear();
        foreach (var (player, count) in stories)
            await GrantFriends(player, count);
    }

    internal static async Task GrantFriends(Player player, int count)
    {
        using var single = KnowledgeCombat.SingleCard();
        var added = new List<CardPileAddResult>();
        for (int i = 0; i < count; i++)
        {
            var friend = player.RunState.CreateCard(CardCatalog.Model("U_CARD_008B"), player);
            added.Add(await CardPileCmd.Add(friend, PileType.Deck));
        }
        await CardActions.PreviewAdded(added, PileType.Deck);
    }
    public static void ResetCombat()
    {
        Opened.Clear();
        StoryRewards.Clear();
    }
    public static async Task OpenCombat(Player player, PlayerChoiceContext context)
    {
        if (player.PlayerCombatState!.TurnNumber != 1 || !Opened.Add(player)) return;
        using var single = KnowledgeCombat.SingleCard();
        foreach (var card in player.PlayerCombatState.AllCards.OfType<ICombatOpeningCard>().ToArray())
            await card.PlayAtCombatOpening(context);
        for (int i = 0; i < OpeningInsights.Get(player); i++)
        {
            var insight = CardCatalog.Create("JK139", player);
            await CardPileCmd.AddGeneratedCardToCombat(insight, PileType.Play, player);
            await CardActions.FreePlay(context, insight);
        }
    }

    public static async Task CopyDeckCard(Player player)
    {
        var candidates = player.Deck.Cards.Where(CardCatalog.IsKnowledge).Where(c => Shine.GetState(c) is not { Remaining: <= 0 }).ToArray();
        if (candidates.Length == 0) return;
        var prompt = new LocString("cards", "JUNNA_JK127.selectionScreenPrompt");
        var selected = await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), candidates, player,
            new CardSelectorPrefs(prompt, 0, 1));
        await CopySingleCards(player, selected);
    }
}
