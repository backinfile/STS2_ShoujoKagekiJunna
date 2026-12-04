using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_279
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardChoices.AccelerateTargets(context, this);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
