using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK37")]
public sealed class JunnaCardJK37() : JunnaArrowCard("JK37", 0, CardRarity.Rare, TargetType.AnyEnemy), ICombatOpeningCard
{
    internal override bool IsPrintedKnowledge => true;
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(50, ValueProp.Move), new DynamicVar("Turns", 9)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
    }

    Task ICombatOpeningCard.PlayAtCombatOpening(PlayerChoiceContext context)
    {
        var target = Owner.Creature.CombatState!.HittableEnemies.FirstOrDefault(enemy => enemy.IsAlive && IsValidTarget(enemy));
        return target == null ? Task.CompletedTask : CardCmd.AutoPlay(context, this, target);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10);
}
