using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA67")]
public sealed class JunnaCardJA67() : JunnaArrowCard("JA67", 2, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(22, ValueProp.Move), new DynamicVar("Turns", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        if (ArrowCombat.Find(this)?.ExhaustsWhenResolved != true)
            await CardActions.FreePlay(context, this, play.Target, keepTarget: true);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}
