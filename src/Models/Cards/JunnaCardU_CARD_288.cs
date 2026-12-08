using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_288")]
[ShoujoKageki.Core.V1.ShineCard(1)]
public sealed class JunnaCardU_CARD_288() : CatalogCard("U_CARD_288", 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(15, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => await Attack(context, CardActions.ResolveTarget(play));

    internal override Task OnPermanentShineDepleted(ShineDepletionContext context)
    {
        ReturningShine.Record(context);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}
