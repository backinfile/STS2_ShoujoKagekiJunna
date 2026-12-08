using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_229")]
public sealed class JunnaCardU_CARD_229() : CatalogCard("U_CARD_229", 3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    private const string DrawCountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 2), new DynamicVar(DrawCountKey, 1)];

    internal const int RequiredEnergyValue = 2;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaShareTogetherPower>(context, Owner.Creature, DynamicVars[DrawCountKey].IntValue, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
