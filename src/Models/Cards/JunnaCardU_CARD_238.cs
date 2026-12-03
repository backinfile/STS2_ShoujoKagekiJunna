using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_238
{
    private int _deckChanges;

    // Keep the stored property name so removal progress from older saves carries over.
    [SavedProperty]
    public int JunnaQuestCardsRemoved
    {
        get => _deckChanges;
        set
        {
            AssertMutable();
            _deckChanges = value;
            DynamicVars["N0"].BaseValue = Math.Max(1, Definition.Values[0].Base - value);
        }
    }

    internal Task CountDeckChanges(int count)
    {
        if (Pile?.Type != PileType.Deck || IsCompleting) return Task.CompletedTask;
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
