using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_226")]
public sealed class JunnaCardU_CARD_226() : CatalogCard("U_CARD_226", 2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    private const string FriendsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(FriendsKey, 1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaPreciousMemoriesPower>(context, Owner.Creature, DynamicVars[FriendsKey].IntValue, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
