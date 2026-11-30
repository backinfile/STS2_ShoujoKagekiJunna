using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

public sealed class PaidReplayCommand : AbstractConsoleCmd
{
    public override string CmdName => "junna_paid_replay";
    public override string Args => "check | prepare";
    public override string Description => "Check native replays combined with Shimmer in a single-enemy combat.";
    public override bool IsNetworked => false;
    public override CmdResult Process(Player? player, string[] args) =>
        player?.Creature.CombatState?.HittableEnemies.Count() != 1
            ? new(false, "Single-enemy combat required")
            : new(WorkbenchSyncProbe.PaidReplays(player!, args.FirstOrDefault() == "prepare"), true, "Paid replay probe started");
}

public static partial class WorkbenchSyncProbe
{
    private sealed record ReplayStart(CardPlay Play, int Energy);
    private static List<ReplayStart>? replayStarts;
    private static int sadnessCreated;

    private static void ObserveReplayStart(CardPlay __1) =>
        replayStarts?.Add(new(__1, __1.Card.Owner.PlayerCombatState!.Energy));

    private static void ObserveCardCreation(CardModel __result)
    {
        if (__result.Id.Entry == "SADNESS") sadnessCreated++;
    }

    internal static async Task PaidReplays(Player player, bool prepare)
    {
        var state = player.PlayerCombatState!;
        var combat = player.Creature.CombatState!;
        var enemy = combat.HittableEnemies.Single();
        var rows = new List<object>();
        var observer = new Harmony("JunnaIntegration.ShimmerReplay");
        var hook = AccessTools.Method(typeof(Hook), nameof(Hook.BeforeCardPlayed));
        var createCard = AccessTools.Method(combat.GetType(), "CreateCard", [typeof(CardModel), typeof(Player)]);
        var speed = Godot.Engine.TimeScale;
        using var choices = TestGameApi.UseSelector(new Selector());

        async Task<CardModel> Native(string id)
        {
            var card = combat.CreateCard(ModelDb.GetById<CardModel>(new ModelId("CARD", id)), player);
            await CardPileCmd.Add(card, PileType.Hand, skipVisuals: true);
            return card;
        }

        async Task Shimmer(int grants = 1)
        {
            var card = await Card(player, "JH19");
            card.BaseReplayCount = grants - 1;
            Expect(await Play(card), "Shimmer should be playable");
        }

        async Task<CardModel> GemTarget()
        {
            var card = await Card(player, "U_CARD_032", PileType.Draw, up: true);
            Expect(await Play(await Native("HIDDEN_GEM")), "Hidden Gem should be playable");
            Expect(card.BaseReplayCount == 2, "Hidden Gem must grant two native replays");
            await CardPileCmd.Draw(Context, player);
            return card;
        }

        async Task Scenario(string name, Func<Task> test)
        {
            try
            {
                await Reset(player);
                replayStarts!.Clear();
                await test();
                rows.Add(new { name, pass = true });
            }
            catch (Exception error)
            {
                rows.Add(new { name, pass = false, error = error.ToString() });
            }
        }

        async Task CheckPlay(CardModel card, int damage, int energy, int[] startEnergy)
        {
            replayStarts!.Clear();
            int hp = enemy.CurrentHp;
            Expect(await Play(card), $"{card.Id} should be playable");
            var starts = replayStarts.Where(s => ReferenceEquals(s.Play.Card, card)).ToArray();
            var energies = starts.Select(s => s.Energy).ToArray();
            Expect(hp - enemy.CurrentHp == damage && state.Energy == energy &&
                   energies.SequenceEqual(startEnergy) && starts.Select(s => s.Play.PlayIndex).SequenceEqual(Enumerable.Range(0, startEnergy.Length)),
                $"{card.Id}: expected damage {damage}, energy {energy}, play starts [{string.Join(",", startEnergy)}]; " +
                $"observed damage {hp - enemy.CurrentHp}, energy {state.Energy}, starts [{string.Join(",", energies)}], " +
                $"indices [{string.Join(",", starts.Select(s => s.Play.PlayIndex))}], " +
                $"last announced count {starts.LastOrDefault()?.Play.PlayCount}, hand [{string.Join(",", state.Hand.Cards.Select(c => c.Id.Entry))}]");
            Expect(!CatalogPower.Has(player, "JH19"), "Shimmer must be consumed");
        }

        if (prepare)
        {
            await Reset(player);
            await GemTarget();
            await CardPileCmd.AddGeneratedCardToCombat(CardCatalog.Create("JH19", player), PileType.Hand, player);
            state.Energy = 6;
            return;
        }

        try
        {
            replayStarts = [];
            observer.Patch(hook, prefix: new HarmonyMethod(typeof(WorkbenchSyncProbe), nameof(ObserveReplayStart)));
            observer.Patch(createCard, postfix: new HarmonyMethod(typeof(WorkbenchSyncProbe), nameof(ObserveCardCreation)));
            Godot.Engine.TimeScale = 8;

            foreach (var (label, start, grants, damage, energy, starts) in new[]
            {
                ("native replay 2 without Shimmer", 4, 0, 96, 9, new[] { 0, 3, 6 }),
                ("cannot pay after first refund", 5, 1, 96, 9, new[] { 0, 3, 6 }),
                ("one paid replay plus two native", 6, 1, 128, 9, new[] { 1, 0, 3, 6 }),
                ("two paid replays plus two native", 6, 2, 160, 8, new[] { 1, 0, 3, 6, 5 })
            })
            {
                await Scenario(label, async () =>
                {
                    var burst = await GemTarget();
                    state.Energy = start;
                    if (grants > 0) await Shimmer(grants);
                    await CheckPlay(burst, damage, energy, starts);
                    Expect(burst.Pile == state.DiscardPile && burst.BaseReplayCount == 2, "Discard original card with its native replays");
                });
            }

            await Scenario("X retains original X for native replay and pays a new X for Shimmer", async () =>
            {
                var wind = await Native("WHIRLWIND");
                wind.BaseReplayCount = 1;
                state.Energy = 3;
                await Shimmer();
                await CheckPlay(wind, 20, 0, [0, 0, 0]);
            });

            await Scenario("zero-cost exhaust resolves three times and exhausts once", async () =>
            {
                var skill = await Card(player, "JK82");
                skill.ExtraReplayThisTurn = 1;
                state.Energy = 1;
                await Shimmer();
                await CheckPlay(skill, 0, 6, [0, 2, 4]);
                Expect(skill.Pile == state.ExhaustPile && state.ExhaustPile.Cards.Count == 1, "One exhausted original");
            });

            await Scenario("power skipped; no paid replay on reuse of the same card", async () =>
            {
                var strike = await Card(player, "JB01");
                strike.BaseReplayCount = 1;
                state.Energy = 5;
                await Shimmer();
                Expect(await Play(await Native("FOOTWORK")) && CatalogPower.Has(player, "JH19"), "Power must leave Shimmer ready");
                await CheckPlay(strike, 18, 1, [2, 1, 1]);
                await CardPileCmd.Add(strike, PileType.Hand, skipVisuals: true);
                await CheckPlay(strike, 12, 0, [0, 0]);
            });

            await Scenario("nested autoplay does not inherit or consume Havoc's replay", async () =>
            {
                var children = new List<CardModel>();
                for (int i = 0; i < 3; i++)
                    children.Add(await Card(player, "JB01", PileType.Draw));
                var havoc = await Native("HAVOC");
                havoc.BaseReplayCount = 1;
                state.Energy = 3;
                await Shimmer();
                await CheckPlay(havoc, 18, 0, [1, 0, 0]);
                Expect(children.All(c => c.Pile == state.ExhaustPile && replayStarts!.Count(s => s.Play.Card == c) == 1),
                    "Each child is played and exhausted once");
            });

            await Scenario("replayed arrow deploys once and resolves three payloads", async () =>
            {
                var arrow = await Card(player, "JB03");
                arrow.BaseReplayCount = 1;
                state.Energy = 3;
                await Shimmer();
                await CheckPlay(arrow, 0, 0, [0, 0, 0]);
                Expect(ArrowCombat.Deployed.Count == 1 && ArrowCombat.Find(arrow)?.PlayCount == 3, "One deployment with three payloads");
                int hp = enemy.CurrentHp;
                await Finish(arrow);
                Expect(hp - enemy.CurrentHp == 75 && arrow.Pile == state.DiscardPile, "Three hits, one discarded arrow");
            });

            foreach (var (native, grants, start, starts, remaining) in new[]
            {
                (0, 0, 4, new[] { 4 }, 4),
                (0, 1, 4, new[] { 3, 3 }, 3),
                (1, 1, 4, new[] { 2, 1, 1 }, 1),
                (1, 2, 4, new[] { 2, 1, 1, 0 }, 0),
                (1, 2, 3, new[] { 1, 0, 0 }, 0)
            })
            {
                await Scenario($"Mourning Blow: {native} native, {grants} grants, {start} energy", async () =>
                {
                    var blow = await Native("MOURNING_BLOW");
                    if (native > 0)
                    {
                        Expect(await Play(await Native("TRANSFIGURE")), "Transfigure should be playable");
                        Expect(blow.BaseReplayCount == 1 && CardActions.Cost(blow) == 1, "Real Transfigure: +1 cost and +1 replay");
                    }
                    state.Energy = start;
                    if (grants > 0) await Shimmer(grants);
                    sadnessCreated = 0;
                    await CheckPlay(blow, starts.Length * 10, remaining, starts);
                    Expect(sadnessCreated == 1 && state.Hand.Cards.Count(c => c.Id.Entry == "SADNESS") == 1,
                        $"Transform once after the final hit, created {sadnessCreated} Sadness cards");
                });
            }

            // Finishing the fight can invalidate subsequent combat fixtures.
            await Scenario("first lethal hit ends the fight before another payment", async () =>
            {
                var strike = await Card(player, "JB01");
                strike.BaseReplayCount = 1;
                state.Energy = 3;
                await Shimmer();
                await CreatureCmd.SetCurrentHp(enemy, 6);
                await CheckPlay(strike, 6, 1, [1]);
            });
        }
        finally
        {
            observer.Unpatch(hook, HarmonyPatchType.Prefix, observer.Id);
            observer.Unpatch(createCard, HarmonyPatchType.Postfix, observer.Id);
            replayStarts = null;
            Godot.Engine.TimeScale = speed;
            string output = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "paid-replay-results.json"));
            File.WriteAllText(output, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
