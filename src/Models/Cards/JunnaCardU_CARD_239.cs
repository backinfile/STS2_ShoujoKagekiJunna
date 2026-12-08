using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_239")]
public sealed class JunnaCardU_CARD_239() : JunnaQuest("U_CARD_239")
{
    private const int RoomsToTravel = 6;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", RoomsToTravel)];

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
        }
    }

    private int RoomsRemaining(int currentFloor, int acquiredFloor)
        => RoomsToTravel - Math.Max(0, currentFloor - acquiredFloor);

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        if (IsMutable && Owner is { } player && FloorAddedToDeck is int acquiredFloor)
            description.Add(new DynamicVar("N0", Math.Max(1, RoomsRemaining(player.RunState.TotalFloor, acquiredFloor))));
    }

    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        if (Pile?.Type != PileType.Deck || FloorAddedToDeck is not int acquiredFloor) return Task.CompletedTask;
        var run = Owner.RunState;
        if (run.CurrentRoomCount != 1 || run.CurrentMapPoint is null || run.TotalFloor <= acquiredFloor)
            return Task.CompletedTask;

        JunnaQuestRoomsRemaining = RoomsRemaining(run.TotalFloor, acquiredFloor);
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
