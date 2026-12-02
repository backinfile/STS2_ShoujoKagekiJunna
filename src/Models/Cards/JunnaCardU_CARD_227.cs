using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_227
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? Owner.Creature;
        if (target.IsAlive) await CreatureCmd.GainBlock(target, DynamicVars.Block, play);
        if (!play.IsLastInSeries || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead ||
            ArrowCombat.Find(this) is not { ExhaustsWhenResolved: false }) return;

        var players = CombatState!.PlayerCreatures.Where(creature => creature.IsAlive).ToArray();
        var next = Owner.RunState.Rng.CombatTargets.NextItem(players);
        await CardExecution.Play(context, this, new CardExecutionRequest { Target = next });
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
