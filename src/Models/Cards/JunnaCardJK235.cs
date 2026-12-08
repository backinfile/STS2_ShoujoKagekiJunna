using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardJK235
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerJK235>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
