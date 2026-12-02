using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_238
{
    private int _cardsRemoved;

    [SavedProperty]
    public int JunnaQuestCardsRemoved
    {
        get => _cardsRemoved;
        set
        {
            AssertMutable();
            _cardsRemoved = value;
            DynamicVars["N0"].BaseValue = Math.Max(1, Definition.Values[0].Base - value);
        }
    }

    internal Task CountRemovedCards(int count)
    {
        if (Pile?.Type != PileType.Deck) return Task.CompletedTask;
        JunnaQuestCardsRemoved += count;
        return JunnaQuestCardsRemoved >= Definition.Values[0].Base ? Complete(GrantFriends) : Task.CompletedTask;
    }

    private async Task GrantFriends()
    {
        await KnowledgeProgress.GrantFriends(Owner, Value("Friends"));
        PlayerCmd.CompleteQuest(this);
        await CardPileCmd.RemoveFromDeck(this, showPreview: false);
    }
}
