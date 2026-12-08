using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA205_POWER")]
public sealed class JunnaPowerJA205() : CardGrantPower("JA205")
{
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJA205.DamagePercentKey)))];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource
#if STS2_MAIN || STS2_BETA
        , CardPlay? cardPlay
#endif
        )
    {
        if (dealer != Owner || cardSource == null || !CardCatalog.IsArrow(cardSource) || _grants.Count == 0)
            return 1m;
        return 1m + _grants[0].V(JunnaCardJA205.DamagePercentKey) / 100m;
    }
}
