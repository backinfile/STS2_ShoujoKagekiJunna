using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_013")]
public sealed class JunnaCardU_CARD_013() : CatalogCard("U_CARD_013", 1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string TurnsKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 50), new DynamicVar(TurnsKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await PowerCmd.Apply<JunnaCagedPower>(context, player.Creature, DynamicVars[TurnsKey].IntValue, player.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
