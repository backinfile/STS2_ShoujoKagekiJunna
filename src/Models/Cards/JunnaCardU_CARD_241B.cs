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

[CustomID("JUNNA_U_CARD_241B")]
public sealed class JunnaCardU_CARD_241B() : JunnaArrowCard("U_CARD_241B", 1, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        if (!play.IsLastInSeries || CombatManager.Instance.IsOverOrEnding ||
            ArrowCombat.Find(this) is not { ExhaustsWhenResolved: false }) return;

        var replacement = CardCatalog.Create("U_CARD_241", Owner);
        if (IsUpgraded) CardCmd.Upgrade(replacement);
        var transformed = await CardCmd.Transform(this, replacement, CardPreviewStyle.None);
        if (transformed is { success: true } result)
            await CardPileCmd.Add(result.cardAdded, PileType.Hand, CardPilePosition.Bottom);
    }
}
