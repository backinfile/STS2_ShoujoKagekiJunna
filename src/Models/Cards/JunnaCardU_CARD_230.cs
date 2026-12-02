using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_230
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaSeverAttackDamagePower>(context, Owner.Creature, Value("Duration"), Owner.Creature, this);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
