using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_226
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaPreciousMemoriesPower>(context, Owner.Creature, Value("Friends"), Owner.Creature, this);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
