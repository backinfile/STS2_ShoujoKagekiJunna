using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA76")]
public sealed class JunnaCardJA76() : CatalogCard("JA76", 1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        var player = Owner;
        var swept = await CardEffects.DealDamage(this, context, play, DynamicVars.Damage.IntValue, 1);
        foreach (var group in swept.GroupBy(r => r.Receiver))
            await CardActions.Fly(context, player, group.Sum(r => r.TotalDamage), group.Key);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
