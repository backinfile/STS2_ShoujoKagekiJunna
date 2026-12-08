using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_225")]
public sealed class JunnaCardU_CARD_225() : CatalogCard("U_CARD_225", 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    private const string CardsKey = "N0";
    private const string HandArrowTurnsKey = "N1";

    internal override int HandArrowTurns => DynamicVars[HandArrowTurnsKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 2), new DynamicVar(HandArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Target?.Player?.PlayerCombatState is not { } teammate) return;
        var draw = teammate.DrawPile;
        var selected = draw.Cards.Take(DynamicVars[CardsKey].IntValue).ToArray();
        int turns = DynamicVars[HandArrowTurnsKey].IntValue;
        await CardExecution.PlayStaged(selected, card => HandArrow.Play(context, card, turns),
            unplayed => CardPileCmd.Add(unplayed.Reverse(), draw, CardPilePosition.Top));
    }

    protected override void OnUpgrade() => DynamicVars[CardsKey].UpgradeValueBy(1);
}
