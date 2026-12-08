using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_243")]
public sealed class JunnaCardU_CARD_243() : CatalogCard("U_CARD_243", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        CardGrantPower.Install<JunnaPowerU_CARD_243>(this, context, play);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
