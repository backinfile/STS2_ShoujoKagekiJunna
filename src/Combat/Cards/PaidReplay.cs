using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

internal static class PaidReplay
{
    // Each OnPlayWrapper has its own async context, including nested plays of the same card.
    private sealed class Series(CardModel card)
    {
        public CardModel Card { get; } = card;
        public List<int> XValues { get; } = [];
        public int Grants;
#if STS2_BETA
        public CardModel? DeferredTransform;
#endif
    }

    private static readonly AsyncLocal<Series?> Current = new();
    private static readonly Action<CardPlay, int> SetPlayCount =
        AccessTools.PropertySetter(typeof(CardPlay), nameof(CardPlay.PlayCount)).CreateDelegate<Action<CardPlay, int>>();

    internal static int[] Capture(CardModel card) =>
        Current.Value is { } series && series.Card == card ? series.XValues.ToArray() : [];

    internal static void PrepareEffect(CardModel card, int index)
    {
        if (card.EnergyCost.CostsX && Current.Value is { } series && series.Card == card && index < series.XValues.Count)
            card.EnergyCost.CapturedXValue = series.XValues[index];
    }

    private static async Task<bool> BuyOne(Series series)
    {
        var card = series.Card;
        if (!card.Owner.PlayerCombatState!.HasEnoughResourcesFor(card, out _))
        {
            series.Grants = 0;
            return false;
        }
        series.Grants--;
        int originalX = card.EnergyCost.CostsX ? card.EnergyCost.CapturedXValue : 0;
        var (energy, _) = await card.SpendResources();
        series.XValues.Add(card.EnergyCost.CostsX ? energy : 0);
        if (card.EnergyCost.CostsX) card.EnergyCost.CapturedXValue = originalX;
        return true;
    }

    private static async Task<int> Reserve(Task<int> generated, Series series)
    {
        int count = await generated;
        var card = series.Card;
        if (HandArrow.OriginalType(card) == CardType.Power || card.Owner.Creature.GetPower<JunnaPowerJH19>() is not { } power)
            return count;

        series.Grants = await power.TakeReplayGrants();
        int originalX = card.EnergyCost.CostsX ? card.EnergyCost.CapturedXValue : 0;
        series.XValues.AddRange(Enumerable.Repeat(originalX, count));
        if (CardCatalog.IsArrow(card))
        {
            // One deployment captures all its payloads and their individual X payments.
            while (series.Grants > 0) await BuyOne(series);
        }
        return series.XValues.Count;
    }

    [HarmonyPatch(typeof(CardModel), "GeneratePlayCount")]
    private static class GenerateCount
    {
        private static void Postfix(CardModel __instance, ref Task<int> __result)
        {
            var series = new Series(__instance);
            Current.Value = series;
            __result = Reserve(__result, series);
        }
    }

    private static async Task AfterEffect(ICombatState combat, PlayerChoiceContext context, CardPlay play)
    {
        if (Current.Value is { Grants: > 0 } series && series.Card == play.Card &&
            (play.IsFirstInSeries || play.IsLastInSeries) && !CombatManager.Instance.IsOverOrEnding && !play.Card.Owner.Creature.IsDead &&
            await BuyOne(series))
        {
            SetPlayCount(play, series.XValues.Count);
#if STS2_BETA
            series.DeferredTransform = play.Card.TransformIntoAfterPlay;
#endif
        }

        await Hook.AfterCardPlayed(combat, context, play);
    }

    private static int ConfirmedCount(int nativeCount) =>
        Current.Value is { XValues.Count: > 0 } series ? series.XValues.Count : nativeCount;

#if STS2_BETA
    private static Series? SeriesWithPendingTransform(CardModel card) =>
        Current.Value is { DeferredTransform: { } pending } series && series.Card == card &&
        card.TransformIntoAfterPlay == pending ? series : null;

    // Transforming removes the original from play and breaks the native loop.
    private static CardModel? ReadyTransform(CardModel card) =>
        SeriesWithPendingTransform(card) is { } series &&
        card.CurrentPlayIndex + 1 < series.XValues.Count && !CombatManager.Instance.IsOverOrEnding
            ? null : card.TransformIntoAfterPlay;

    [HarmonyPatch]
    private static class MourningBlowTransform
    {
        private static MethodBase TargetMethod() => AccessTools.AsyncMoveNext(
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Models.Cards.MourningBlow), "OnPlay"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(CardPlay), nameof(CardPlay.IsLastInSeries)),
                AccessTools.Method(typeof(MourningBlowTransform), nameof(NeedsTransform)));

        // Keep the Sadness already created by the original hit across the paid replays.
        private static bool NeedsTransform(CardPlay play) =>
            play.IsLastInSeries && SeriesWithPendingTransform(play.Card) == null;
    }
#endif

    [HarmonyPatch]
    private static class NativePlayLoop
    {
        private static MethodBase TargetMethod() => AccessTools.AsyncMoveNext(
            AccessTools.Method(typeof(CardModel), nameof(CardModel.OnPlayWrapper)));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
#if STS2_BETA
            instructions = instructions.MethodReplacer(
                AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.TransformIntoAfterPlay)),
                AccessTools.Method(typeof(PaidReplay), nameof(ReadyTransform)));
#endif
            var code = instructions.MethodReplacer(AccessTools.Method(typeof(Hook), nameof(Hook.AfterCardPlayed)),
                AccessTools.Method(typeof(PaidReplay), nameof(AfterEffect))).ToList();
            // The loop bound and each new CardPlay read the same native count field.
            var count = new CodeMatcher(code)
                .MatchStartForward(new CodeMatch(OpCodes.Ldfld),
                    new CodeMatch(i => i.Calls(AccessTools.PropertySetter(typeof(CardPlay), nameof(CardPlay.PlayCount)))))
                .ThrowIfInvalid("Cannot locate the native card play count").Operand;
            foreach (var instruction in code)
            {
                yield return instruction;
                if (instruction.LoadsField((FieldInfo)count))
                    yield return CodeInstruction.Call(typeof(PaidReplay), nameof(ConfirmedCount));
            }
        }
    }
}
