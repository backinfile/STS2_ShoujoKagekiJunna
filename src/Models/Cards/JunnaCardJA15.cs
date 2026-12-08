using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA15")]
public sealed class JunnaCardJA15() : JunnaArrowCard("JA15", 1, CardRarity.Uncommon, TargetType.Self)
{
    private const string DrawCountKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 3), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars[DrawCountKey].UpgradeValueBy(1);
}
