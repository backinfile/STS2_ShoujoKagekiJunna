using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_343
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_343>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_344
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_344>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_344B
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_344B>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_346
{
    private static readonly ConditionalWeakTable<CardEnergyCost, object> DiscountedCosts = new();

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard,
            cost => DiscountedCosts.GetOrCreateValue(cost));
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();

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

public sealed partial class JunnaCardU_CARD_347
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        var arrows = ArrowCombat.WaitingFor(Owner).Select(arrow => arrow.Card)
            .Where(card => card.IsUpgradable).ToArray();
        if (arrows.Length == 0) return;
        if (IsUpgraded)
            CardCmd.Upgrade(arrows, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.HorizontalLayout);
        else
            CardCmd.Upgrade(Owner.RunState.Rng.CombatCardSelection.NextItem(arrows)!);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_348
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Draw);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
