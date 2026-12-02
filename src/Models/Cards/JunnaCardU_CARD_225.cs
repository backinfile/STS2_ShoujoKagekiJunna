using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_225
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Target?.Player?.PlayerCombatState is not { } teammate) return;
        var draw = teammate.DrawPile;
        var selected = draw.Cards.Take(Value("Cards")).ToArray();
        int turns = Value("HandArrowTurns");
        await CardExecution.PlayStaged(selected, card => HandArrow.Play(context, card, turns),
            unplayed => CardPileCmd.Add(unplayed.Reverse(), draw, CardPilePosition.Top));
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
