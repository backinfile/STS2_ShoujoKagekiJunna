using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA87")]
public sealed class JunnaCardJA87() : CatalogCard("JA87", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string CardsKey = "N0";
    private const string HandArrowTurnsKey = "N1";

    internal override int HandArrowTurns => DynamicVars[HandArrowTurnsKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 1), new DynamicVar(HandArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJA87>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
