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

[CustomID("JUNNA_U_CARD_286_POWER")]
public sealed class JunnaPowerU_CARD_286() : CatalogPower("U_CARD_286")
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
