using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_188")]
public sealed class JunnaCardU_CARD_188() : CatalogCard("U_CARD_188", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string TurnsKey = "N0";
    private const string DamagePercentKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(TurnsKey, 1), new DynamicVar(DamagePercentKey, 25)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        await PowerCmd.Apply<JunnaPowerU_CARD_188>(context, creature, DynamicVars[TurnsKey].IntValue, creature, this);
        await PowerCmd.Apply<JunnaMeteorDamagePower>(context, creature, DynamicVars[DamagePercentKey].IntValue, creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[DamagePercentKey].UpgradeValueBy(25);
}
