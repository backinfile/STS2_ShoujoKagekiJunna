using MegaCrit.Sts2.Core.Entities.Cards;
using ShoujoKagekiJunna.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardA
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardActions.Generate(Owner, "B", Value("Cards"), PileType.Discard, CardPilePosition.Bottom);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
