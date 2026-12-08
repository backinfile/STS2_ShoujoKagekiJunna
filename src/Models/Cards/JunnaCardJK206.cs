using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK206")]
public sealed class JunnaCardJK206() : CatalogCard("JK206", 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override bool IsPrintedKnowledge => true;
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(0, ValueProp.Move), new ExtraDamageVar(1), new CountedDamageVar(static card => card.Owner.Deck.Cards.Count)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(8);
}
