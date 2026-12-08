using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_012")]
public sealed class JunnaCardU_CARD_012() : JunnaArrowCard("U_CARD_012", 0, CardRarity.Rare, TargetType.AnyEnemy), IArrowPlayFollower
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
    }

    Task IArrowPlayFollower.Follow(PlayerChoiceContext context, CardPlay play)
    {
        if (this == play.Card || HasBeenRemovedFromState || Pile == null || Pile.Type == PileType.Play
            || ArrowCombat.Find(this) != null) return Task.CompletedTask;
        var target = CardTargets.IsValid(this, play.Target) ? play.Target : null;
        HandArrow.Restore(this);
        return CardCmd.AutoPlay(context, this, target);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
