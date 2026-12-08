using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_034")]
public sealed class JunnaCardU_CARD_034() : CatalogCard("U_CARD_034", 3, CardType.Skill, CardRarity.Uncommon, TargetType.None)
{
    private const string DrawCountKey = "N0";
    private const string HandArrowTurnsKey = "N1";

    internal override int HandArrowTurns => DynamicVars[HandArrowTurnsKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 8), new DynamicVar(HandArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await CardActions.DrawWithArrowOverflow(context, player, DynamicVars[DrawCountKey].IntValue, DynamicVars[HandArrowTurnsKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars[DrawCountKey].UpgradeValueBy(2);
}
