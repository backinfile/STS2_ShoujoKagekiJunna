using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_228
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [..base.CanonicalVars, new CountedDamageVar(CountTeamDeck, "N0")];

    private static int CountTeamDeck(CardModel card) => card.IsMutable && card.Owner is { } player
        ? (card.CombatState?.Players ?? player.RunState.Players).Sum(member => member.Deck.Cards.Count)
        : 0;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);
    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
