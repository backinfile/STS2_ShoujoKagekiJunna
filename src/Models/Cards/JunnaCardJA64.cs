using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA64")]
public sealed class JunnaCardJA64() : JunnaArrowCard("JA64", 0, CardRarity.Uncommon, TargetType.AllEnemies)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), AttackHitCount.DeclarePrinted(5), new DynamicVar("Turns", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => await Attack(context, play);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
        DynamicVars["Repeat"].UpgradeValueBy(1);
    }
}
