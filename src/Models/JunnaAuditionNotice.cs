using BaseLib.Abstracts;
using BaseLib.Utils;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_AUDITION_NOTICE")]
public sealed class JunnaAuditionNotice : CustomEventModel
{
    private static readonly SavedSpireField<Player, string> Outcome = new(() => null, "JunnaAuditionNoticeOutcome");
    private Task? _choice;

    public override string CustomInitialPortraitPath => JunnaMod.ResourceRoot + "images/events/audition_notice.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(0)];

    public override bool IsAllowed(IRunState runState) => runState is RunState run
        && run.CurrentActIndex == 0 && !run.VisitedEventIds.Contains(Id)
        && run.Players.All(player => player.Character is Junna) && JunnaQuests.Available().Length > 0;

    public override void CalculateVars() => DynamicVars.HpLoss.BaseValue = Math.Max(1, Owner!.Creature.MaxHp / 10);

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (Outcome.Get(Owner!) is { } page)
        {
            SetEventFinished(PageDescription(page));
            return;
        }
        base.SetInitialEventState(isPreFinished);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, SignUp, $"{Id.Entry}.pages.INITIAL.options.SIGN_UP",
            JunnaQuests.Available().Select(card => new CardHoverTip(card))),
        new EventOption(this, Leave, $"{Id.Entry}.pages.INITIAL.options.LEAVE").ThatDoesDamage(DynamicVars.HpLoss.BaseValue)
    ];

    private Task SignUp() => _choice ??= AddSelectedTasks();
    private Task Leave() => _choice ??= PayHp();

    private async Task AddSelectedTasks()
    {
        var player = Owner!;
        var options = JunnaQuests.Available().Select(card => player.RunState.CreateCard(card, player)).ToArray();
        var prefs = new CardSelectorPrefs(L10NLookup($"{Id.Entry}.selectionPrompt"), 1, options.Length);
        var selected = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), options, player, prefs)).ToArray();
        var added = await CardPileCmd.Add(selected, PileType.Deck);
        CardCmd.PreviewCardPileAdd(added, 2f, CardPreviewStyle.EventLayout);
        await Finish("SIGN_UP");
    }

    private async Task PayHp()
    {
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await Finish("LEAVE");
    }

    private async Task Finish(string page)
    {
        var player = Owner!;
        Outcome.Set(player, page);
        player.RunState.Act.RemoveEventFromSet(CanonicalInstance);
        SetEventFinished(PageDescription(page));
        if (player.RunState.CurrentRoom is EventRoom room && room.CanonicalEvent.Id == Id
            && RunManager.Instance.EventSynchronizer.Events.All(model => model.IsFinished))
        {
            room.MarkPreFinished();
            await SaveManager.Instance.SaveRun(room);
        }
    }
}
