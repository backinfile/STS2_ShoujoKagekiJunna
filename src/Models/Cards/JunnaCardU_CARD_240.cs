using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_240")]
public sealed class JunnaCardU_CARD_240() : CatalogCard("U_CARD_240", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Unpowered)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        CardGrantPower.Install<JunnaPowerU_CARD_240>(this, context, play);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
