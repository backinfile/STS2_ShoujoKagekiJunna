using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_348")]
public sealed class JunnaCardU_CARD_348() : CatalogCard("U_CARD_348", 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string CardsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 2), new DynamicVar("N1", 0)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardActions.ChooseDiscardedFreeUntilPlayed(context, this, DynamicVars[CardsKey].IntValue);

    protected override void OnUpgrade() => DynamicVars[CardsKey].UpgradeValueBy(1);
}
