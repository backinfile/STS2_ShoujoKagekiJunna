using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_005")]
public sealed class JunnaCardU_CARD_005() : JunnaArrowCard("U_CARD_005", 2, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string CardsKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(20, ValueProp.Move), new DynamicVar(CardsKey, 2), new DynamicVar("Turns", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        var player = Owner;
        await Attack(context, play);
        for (int i = 0; i < DynamicVars[CardsKey].IntValue; i++)
        {
            using var single = KnowledgeCombat.SingleCard();
            var copy = CardCopies.ForCombat(this, player, CardCopyPurpose.TemporaryCopy);
            await GeneratedArrowPresentation.Play(copy,
                () => CardActions.FreePlay(context, copy, play.Target, keepTarget: true));
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}
