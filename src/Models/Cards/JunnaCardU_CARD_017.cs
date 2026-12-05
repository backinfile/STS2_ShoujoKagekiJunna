using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_017
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        int count = CardTutors.CountHandCategories(this);
        if (count > 0) await CardPileCmd.Draw(context, count, Owner);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
