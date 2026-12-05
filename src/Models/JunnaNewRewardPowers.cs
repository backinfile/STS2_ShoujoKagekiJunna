using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaPowerU_CARD_286
{
    protected override string IconId => "NEXT_CARD_BONUS";

    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer,
        DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || AttackEventHistory.Ordinal(result) != 1) return;
        Flash();
        await PowerCmd.Apply<JunnaPositionStrengthPower>(
            context, Owner, result.TotalDamage * Amount, Owner, cardSource);
    }
}

public sealed partial class JunnaPowerU_CARD_287
{
    protected override string IconId => "NEXT_CARD_BONUS";

    protected override int AmountPerGrant(Grant grant) => grant.V("Delay");

    protected override void Installed(CatalogCard card)
        => ArrowCombat.DelayAll(card.Owner, card.Value("Delay"));

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource
#if STS2_MAIN || STS2_BETA
        , CardPlay? cardPlay
#endif
        ) => dealer == Owner && props.IsPoweredAttack() ? (decimal)Math.Pow(2, _grants.Count) : 1m;
}

[CustomID("JUNNA_POSITION_STRENGTH_POWER")]
public sealed class JunnaPositionStrengthPower : TemporaryStrengthPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<JunnaCardU_CARD_286>();
    public string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/NEXT_CARD_BONUS.png";
    public string CustomBigIconPath => CustomPackedIconPath;
    public string CustomBigBetaIconPath => CustomBigIconPath;
}
