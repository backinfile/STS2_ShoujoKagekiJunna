using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_033
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        if (creature.GetPower<JunnaTripleDamagePower>() == null)
            await PowerCmd.Apply<JunnaTripleDamagePower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
