using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public abstract partial class CardGrantPower
{
    protected virtual Task TurnStarted(Grant grant, PlayerChoiceContext context) => Task.CompletedTask;
    protected virtual Task TurnEnding(Grant grant, PlayerChoiceContext context) => Task.CompletedTask;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        foreach (var grant in _grants.ToArray()) await TurnStarted(grant, context);
        if (RemainingTriggers != null) Synchronize();
    }
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        foreach (var grant in _grants.ToArray()) await TurnEnding(grant, context);
    }
}
