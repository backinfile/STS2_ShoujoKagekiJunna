using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_287_POWER")]
public sealed class JunnaPowerU_CARD_287() : CardGrantPower("U_CARD_287")
{
    protected override int StackAmount() => Amount;

    protected override bool UsesNativeDescription => true;

    protected override string IconId => "NEXT_CARD_BONUS";

    protected override int AmountPerGrant(Grant grant) => grant.V(JunnaCardU_CARD_287.DelayKey);

    protected override void Installed(CatalogCard card)
        => ArrowCombat.DelayAll(card.Owner, card.DynamicVars[JunnaCardU_CARD_287.DelayKey].IntValue);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource
#if STS2_MAIN || STS2_BETA
        , CardPlay? cardPlay
#endif
        ) => dealer == Owner && props.IsPoweredAttack() ? (decimal)Math.Pow(2, _grants.Count) : 1m;
}
