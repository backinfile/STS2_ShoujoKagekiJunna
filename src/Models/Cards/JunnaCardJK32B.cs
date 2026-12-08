using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK32B")]
public sealed class JunnaCardJK32B() : JunnaArrowCard("JK32B", 1, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override bool IsPrintedKnowledge => true;
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new DynamicVar("N1", 0), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        var player = Owner;
        await Attack(context, play); CardEffects.SetNamedFree(player, "JK32", "JK32C");
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
