using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_210
{
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("InBattle", CombatManager.Instance.IsInProgress);
    }

    internal Task RemoveDefend()
    {
        var defenses = Owner.Deck.Cards.OfType<JunnaDefend>().ToArray();
        return defenses.Length == 0 ? Task.CompletedTask
            : CardPileCmd.RemoveFromDeck(Owner.RunState.Rng.Niche.NextItem(defenses)!);
    }

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);
    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
