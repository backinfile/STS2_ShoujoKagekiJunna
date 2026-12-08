using System.Runtime.CompilerServices;
using BaseLib.Utils.Attributes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_343")]
public sealed class JunnaCardU_CARD_343() : CatalogCard("U_CARD_343", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal const string TurnsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(TurnsKey, 1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardGrantPower.Install<JunnaPowerU_CARD_343>(this, context, play);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
