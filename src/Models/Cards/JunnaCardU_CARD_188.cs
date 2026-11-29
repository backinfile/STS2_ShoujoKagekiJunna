using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_188
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        await PowerCmd.Apply<JunnaPowerU_CARD_188>(context, creature, Value("Turns"), creature, this);
        await PowerCmd.Apply<JunnaMeteorDamagePower>(context, creature, Value("DamagePercent"), creature, this);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
