using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

public static class CostChanges
{
    private static readonly ConditionalWeakTable<CardEnergyCost, HashSet<string>> FreeUntilPlayedSources = new();

    internal static void SetFreeUntilPlayed(CardModel card, JunnaCard source)
    {
        var cost = card.EnergyCost;
        cost.SetUntilPlayed(0);
        FreeUntilPlayedSources.GetOrCreateValue(cost).Add(CardCatalog.Get(source.DesignId).ModelId);
        card.InvokeEnergyCostChanged();
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
    private static class DiscountTips
    {
        private static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (!FreeUntilPlayedSources.TryGetValue(__instance.EnergyCost, out var sources)) return;
            foreach (string id in sources)
                __result = __result.Append(new HoverTip(new LocString("cards", id + ".title"),
                    new LocString("gameplay_ui", "JUNNA.FREE_UNTIL_PLAYED")));
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.Clone))]
    private static class CopyDiscountTips
    {
        private static void Postfix(CardEnergyCost __instance, CardEnergyCost __result)
        {
            if (FreeUntilPlayedSources.TryGetValue(__instance, out var sources))
                FreeUntilPlayedSources.GetOrCreateValue(__result).UnionWith(sources);
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.AfterCardPlayedCleanup))]
    private static class ClearDiscountTips
    {
        private static void Postfix(CardEnergyCost __instance) => FreeUntilPlayedSources.Remove(__instance);
    }

    private sealed class FormerX { public int Captured; }
    private static readonly ConditionalWeakTable<CardModel, FormerX> FixedX = new();
    internal static void CaptureFreePayment(CardModel card)
    { if (FixedX.TryGetValue(card, out var state)) state.Captured = 0; }
    public static void SetFixed(CardModel card, int amount)
    {
        if (card.EnergyCost.CostsX)
        {
            FixedX.GetOrCreateValue(card).Captured = card.EnergyCost.CapturedXValue;
            var cost = new CardEnergyCost(card, card.EnergyCost.Canonical, false);
            AccessTools.Field(typeof(CardModel), "_energyCost").SetValue(card, cost);
        }
        card.EnergyCost.SetThisCombat(amount);
        card.InvokeEnergyCostChanged();
    }
    [HarmonyPatch(typeof(CardModel), "SpendEnergy")]
    private static class CapturePayment
    {
        private static void Prefix(CardModel __instance, int amount)
        { if (FixedX.TryGetValue(__instance, out var state)) state.Captured = amount; }
    }
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.ResolveEnergyXValue))]
    private static class ResolveFixedX
    {
        private static bool Prefix(CardModel __instance, ref int __result)
        {
            if (!FixedX.TryGetValue(__instance, out var state)) return true;
            __result = Hook.ModifyXValue(__instance.CombatState!, __instance, state.Captured);
            return false;
        }
    }
    internal static void Copy(CardModel source, CardModel copy)
    {
        if (!FixedX.TryGetValue(source, out var state)) return;
        FixedX.GetOrCreateValue(copy).Captured = state.Captured;
        var cost = new CardEnergyCost(copy, copy.EnergyCost.Canonical, false);
        cost.SetThisCombat(source.EnergyCost.GetWithModifiers(CostModifiers.Local));
        AccessTools.Field(typeof(CardModel), "_energyCost").SetValue(copy, cost);
    }
}
