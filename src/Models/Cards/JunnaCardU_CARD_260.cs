using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_260")]
public sealed class JunnaCardU_CARD_260() : CatalogCard("U_CARD_260", 0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string NewCostKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new DynamicVar(NewCostKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        CostChanges.SetFixed(this, DynamicVars[NewCostKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
