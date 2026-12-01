using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_207
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        var creature = Owner.Creature;
        await PowerCmd.Apply<JunnaLightTheWayPower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
