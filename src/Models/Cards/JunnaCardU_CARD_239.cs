using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_239
{
    private int _roomsRemaining = -1;

    protected override string QuestNoteKey => "JUNNA.QUEST.next_station";

    [SavedProperty]
    public int JunnaQuestRoomsRemaining
    {
        get => _roomsRemaining;
        set
        {
            AssertMutable();
            _roomsRemaining = value;
            DynamicVars["N0"].BaseValue = value < 0 ? Definition.Values[0].Base : Math.Max(1, value);
        }
    }

    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        if (Pile?.Type != PileType.Deck || FloorAddedToDeck is not int acquiredFloor) return Task.CompletedTask;
        var run = Owner.RunState;
        if (run.CurrentRoomCount != 1 || run.CurrentMapPoint is null || run.TotalFloor <= acquiredFloor)
            return Task.CompletedTask;

        JunnaQuestRoomsRemaining = Definition.Values[0].Base - (run.TotalFloor - acquiredFloor);
        return JunnaQuestRoomsRemaining <= 0 ? Complete(TransformIntoRare) : Task.CompletedTask;
    }

    private async Task TransformIntoRare()
    {
        var player = Owner;
        var rares = player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(card => card.Rarity == CardRarity.Rare && CardCatalog.IsRewardCard(card)).ToArray();
        var canonical = player.PlayerRng.Rewards.NextItem(rares);
        if (canonical == null) return;
        var replacement = player.RunState.CreateCard(canonical, player);
        PlayerCmd.CompleteQuest(this);
        var result = await CardCmd.Transform(this, replacement);
        if (result is { success: true } transformed && CardCatalog.IsKnowledge(transformed.cardAdded))
            await KnowledgeCombat.GrantPartners(transformed.cardAdded, PileType.Deck);
    }
}
