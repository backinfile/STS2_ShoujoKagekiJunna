using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_238")]
public sealed class JunnaCardU_CARD_238() : JunnaQuest("U_CARD_238")
{
    private const int RequiredDeckChanges = 3;

    private const string FriendsKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", RequiredDeckChanges), new DynamicVar(FriendsKey, 5)];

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
            DynamicVars["N0"].BaseValue = Math.Max(1, RequiredDeckChanges - value);
        }
    }

    internal Task CountDeckChanges(int count)
    {
        if (Pile?.Type != PileType.Deck || IsCompleting) return Task.CompletedTask;
        JunnaQuestCardsRemoved += count;
        return JunnaQuestCardsRemoved >= RequiredDeckChanges ? Complete(GrantFriends) : Task.CompletedTask;
    }

    private async Task GrantFriends()
    {
        await KnowledgeProgress.GrantFriends(Owner, DynamicVars[FriendsKey].IntValue);
        PlayerCmd.CompleteQuest(this);
        await CardPileCmd.RemoveFromDeck(this, showPreview: false);
    }
}
