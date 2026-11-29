using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_188_POWER")]
public sealed class JunnaPowerU_CARD_188 : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/U_CARD_188_ACCELERATION.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card is not JunnaCardJA81B || play.Card.Owner.Creature != Owner || !play.IsFirstInSeries
            || ArrowCombat.Find(play.Card) is not { } meteor) return;

        Flash();
        await ArrowCombat.Accelerate(context, meteor, Amount);
    }
}

[CustomID("JUNNA_U_CARD_188_DAMAGE_POWER")]
public sealed class JunnaMeteorDamagePower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/U_CARD_188_DAMAGE.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource
#if STS2_MAIN || STS2_BETA
        , CardPlay? cardPlay
#endif
        ) => dealer == Owner && cardSource is JunnaCardJA81B ? 1m + Amount / 100m : 1m;
}
