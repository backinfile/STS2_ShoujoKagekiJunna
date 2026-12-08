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

[CustomID("JUNNA_U_CARD_344B")]
public sealed class JunnaCardU_CARD_344B() : CatalogCard("U_CARD_344B", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;

    internal const string TriggerCostKey = "N0";
    internal const string DrawCountKey = "N1";
    internal const string DrawCostKey = "N2";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(TriggerCostKey, 0), new DynamicVar(DrawCountKey, 1), new DynamicVar(DrawCostKey, 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardGrantPower.Install<JunnaPowerU_CARD_344B>(this, context, play);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
