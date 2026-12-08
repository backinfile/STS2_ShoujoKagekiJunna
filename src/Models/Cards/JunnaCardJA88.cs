using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA88")]
public sealed class JunnaCardJA88() : CatalogCard("JA88", 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string HandArrowTurnsKey = "N1";

    internal override int HandArrowTurns => DynamicVars[HandArrowTurnsKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new DynamicVar(HandArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        if (!CombatManager.Instance.IsOverOrEnding) await HandArrow.Select(context, this, CardPile.MaxCardsInHand, optional: true);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}
