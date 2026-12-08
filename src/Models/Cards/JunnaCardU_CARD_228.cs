using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_228")]
public sealed class JunnaCardU_CARD_228() : CatalogCard("U_CARD_228", 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(0, ValueProp.Move), new DynamicVar("N0", 1), new CountedDamageVar(CountTeamDeck, "N0")];

    private static int CountTeamDeck(CardModel card) => card.IsMutable && card.Owner is { } player
        ? (card.CombatState?.Players ?? player.RunState.Players).Sum(member => member.Deck.Cards.Count)
        : 0;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10);
}
