using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_227")]
public sealed class JunnaCardU_CARD_227() : JunnaArrowCard("U_CARD_227", 2, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move), new DynamicVar("Turns", 1)];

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

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}
