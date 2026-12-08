using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JG37")]
public sealed class JunnaCardJG37() : CatalogCard("JG37", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string DrawCountKey = "N0";
    private const string CardsKey = "N1";
    private const string HandArrowTurnsKey = "N2";

    internal override int HandArrowTurns => DynamicVars[HandArrowTurnsKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 2), new DynamicVar(CardsKey, 1), new DynamicVar(HandArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
        await HandArrow.Select(context, this, DynamicVars[CardsKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars[DrawCountKey].UpgradeValueBy(1);
}
