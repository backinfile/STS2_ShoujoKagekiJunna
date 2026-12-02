using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_229
{
    internal const int RequiredEnergyValue = 2;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaShareTogetherPower>(context, Owner.Creature, Value("DrawCount"), Owner.Creature, this);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
