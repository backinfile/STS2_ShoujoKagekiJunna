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
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_346")]
public sealed class JunnaCardU_CARD_346() : CatalogCard("U_CARD_346", 1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new DynamicVar("N1", 0)];

    private static readonly ConditionalWeakTable<CardEnergyCost, object> DiscountedCosts = new();

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard,
            cost => DiscountedCosts.GetOrCreateValue(cost));
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
    private static class DiscountTip
    {
        private static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (DiscountedCosts.TryGetValue(__instance.EnergyCost, out _))
                __result = __result.Append(new HoverTip(new LocString("cards", "JUNNA_U_CARD_346.title"),
                    new LocString("gameplay_ui", "JUNNA.REBIRTH_DISCOUNT")));
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.Clone))]
    private static class CopyDiscountTip
    {
        private static void Postfix(CardEnergyCost __instance, CardEnergyCost __result)
        {
            if (DiscountedCosts.TryGetValue(__instance, out _))
                DiscountedCosts.GetOrCreateValue(__result);
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.AfterCardPlayedCleanup))]
    private static class ClearDiscountTip
    {
        private static void Postfix(CardEnergyCost __instance) => DiscountedCosts.Remove(__instance);
    }
}
