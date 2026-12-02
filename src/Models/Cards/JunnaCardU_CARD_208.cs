using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_208
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<JunnaHuntingRevuePower>(context, target, Value("Debuff"), Owner.Creature, this);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
