using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_207")]
public sealed class JunnaCardU_CARD_207() : CatalogCard("U_CARD_207", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new DynamicVar("N1", 2), new DynamicVar("N2", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        var creature = Owner.Creature;
        await PowerCmd.Apply<JunnaLightTheWayPower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
