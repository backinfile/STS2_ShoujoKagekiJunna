using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK314")]
public sealed class JunnaCardJK314() : CatalogCard("JK314", 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override bool IsPrintedKnowledge => true;
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string CardsPerExtraHitKey = "N1";
    private const string ExtraHitsKey = "N2";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new DynamicVar(CardsPerExtraHitKey, 1), new DynamicVar(ExtraHitsKey, 1), .. AttackHitCount.DeclareCalculated(static (card, _) => ((JunnaCardJK314)card).ExtraHits())];

    private int ExtraHits() => DepletedPartners() / DynamicVars[CardsPerExtraHitKey].IntValue * DynamicVars[ExtraHitsKey].IntValue;

    private int DepletedPartners()
    {
        if (!IsMutable || Owner is not { } owner) return 0;
        string partner = ModelDb.Card<JunnaCardJK122B>().Id.ToString();
        return Shine.GetDepletedCards(owner).Count(entry => entry.ModelId == partner);
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
