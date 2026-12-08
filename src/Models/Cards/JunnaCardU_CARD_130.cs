using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_130")]
public sealed class JunnaCardU_CARD_130() : CatalogCard("U_CARD_130", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string PerArrowKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new DynamicVar(PerArrowKey, 4)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => Attack(context, CardActions.ResolveTarget(play));

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource
#if STS2_MAIN || STS2_BETA
        , CardPlay? cardPlay
#endif
        )
    {
        if (!props.IsPoweredAttack() || cardSource != this)
            return 0m;
        return DynamicVars[PerArrowKey].IntValue * ArrowCombat.WaitingFor(Owner).Count(arrow => arrow.Card != this);
    }

    protected override void OnUpgrade() => DynamicVars[PerArrowKey].UpgradeValueBy(2);
}
