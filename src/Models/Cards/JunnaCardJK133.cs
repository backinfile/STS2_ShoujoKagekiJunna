using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK133")]
[ShoujoKageki.Core.V1.ShineCard(6)]
public sealed class JunnaCardJK133() : JunnaArrowCard("JK133", 0, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override bool IsPrintedKnowledge => true;
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string DrawCountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new DynamicVar(DrawCountKey, 1), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
