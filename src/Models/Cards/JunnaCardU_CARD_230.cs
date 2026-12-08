using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_230")]
public sealed class JunnaCardU_CARD_230() : CatalogCard("U_CARD_230", 3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string DurationKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DurationKey, 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => PowerCmd.Apply<JunnaSeverAttackDamagePower>(context, Owner.Creature, DynamicVars[DurationKey].IntValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars[DurationKey].UpgradeValueBy(1);
}
