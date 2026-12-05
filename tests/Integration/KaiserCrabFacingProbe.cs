using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

public sealed class KaiserCrabFacingProbe : AbstractConsoleCmd
{
    public override string CmdName => "junna_kaiser_crab";
    public override string Args => "check | prepare";
    public override string Description => "Check Junna's facing and arrows against the Kaiser Crab claws.";
    public override bool IsNetworked => false;

    public override CmdResult Process(Player? player, string[] args)
        => player?.Creature.GetPower<SurroundedPower>() == null
            ? new(false, "The Kaiser Crab fight is required.")
            : new(args.Contains("prepare") ? Prepare(player) : Check(player), true, "Kaiser Crab probe started.");

    private static async Task<CardModel> Add(Player player, string id)
    {
        var card = CardCatalog.Create(id, player);
        await CardPileCmd.Add(card, PileType.Hand);
        return card;
    }

    private static async Task Prepare(Player player)
    {
        foreach (var card in player.PlayerCombatState!.Hand.Cards.ToArray())
            await CardPileCmd.RemoveFromCombat(card);
        player.PlayerCombatState.Energy = 10;
        foreach (string id in new[] { "JB01", "JB01", "JB03", "JA71" })
            await Add(player, id);
    }

    private static async Task Check(Player player)
    {
        var rows = new List<object>();
        string output = System.Environment.GetEnvironmentVariable("JUNNA_CRAB_PROBE_REPORT")
            ?? Path.GetFullPath("../../../out/tmp/kaiser-crab-facing/checks.json");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        try
        {
            var combat = player.Creature.CombatState!;
            var left = combat.HittableEnemies.Single(target => target.Monster?.Id.Entry == "CRUSHER");
            var right = combat.HittableEnemies.Single(target => target.Monster?.Id.Entry == "ROCKET");
            var surrounded = player.Creature.GetPower<SurroundedPower>()!;
            var node = NCombatRoom.Instance!.GetCreatureNode(player.Creature)!;
            var animator = node.Visuals.GetNode<AnimationPlayer>("AnimationPlayer");
            var context = new ThrowingPlayerChoiceContext();
            player.PlayerCombatState!.Energy = 20;

            bool Mirrored() => node.Body.GetGlobalTransform().Determinant() < 0;
            bool Faces(SurroundedPower.Direction direction) => surrounded.Facing == direction
                && Mirrored() == (direction == SurroundedPower.Direction.Left);
            async Task<bool> Play(string cardId, Creature target)
                => await TestGameApi.PaidPlay(context, await Add(player, cardId), target);

            int leftHp = left.CurrentHp;
            Verify("left attack selects and hits Crusher", await Play("JB01", left) && left.CurrentHp < leftHp);
            await Task.Delay(1100);
            Verify("left attack remains left-facing during idle", Faces(SurroundedPower.Direction.Left));

            int rightHp = right.CurrentHp;
            Verify("right attack selects and hits Rocket", await Play("JB01", right) && right.CurrentHp < rightHp);
            await Task.Delay(1100);
            Verify("right attack remains right-facing during idle", Faces(SurroundedPower.Direction.Right));

            var card = await Add(player, "JB03");
            Verify("left arrow is played", await TestGameApi.PaidPlay(context, card, left));
            var arrow = ArrowCombat.Find(card)!;
            int turns = arrow.Remaining;
            Verify("left arrow locks Crusher", arrow.Target == left);
            await ArrowCombat.RetargetEnemies(context, player, right);
            Verify("explicit switch locks Rocket and preserves countdown", arrow.Target == right && arrow.Remaining == turns);
            await ArrowCombat.RetargetEnemies(context, player, left);
            Verify("switching back locks Crusher and preserves countdown", arrow.Target == left && arrow.Remaining == turns);

            var second = await Add(player, "JB03");
            await TestGameApi.PaidPlay(context, second, left);
            bool leftReleaseFrame = false;
            bool wrongReleaseFrame = false;
            var tree = (SceneTree)Engine.GetMainLoop();
            void Sample()
            {
                if (animator.CurrentAnimation != "ArrowAttack") return;
                leftReleaseFrame = true;
                wrongReleaseFrame |= !Faces(SurroundedPower.Direction.Left);
            }
            tree.ProcessFrame += Sample;
            try
            {
                leftHp = left.CurrentHp;
                await ArrowCombat.Accelerate(context, ArrowCombat.Find(second)!, 100);
                Verify("arrow actually hits Crusher", left.CurrentHp < leftHp);
            }
            finally { tree.ProcessFrame -= Sample; }
            Verify("release pose remains left-facing", leftReleaseFrame && !wrongReleaseFrame);

            await CreatureCmd.Kill(left);
            Verify("Crusher's death retargets to Rocket without altering countdown", arrow.Target == right && arrow.Remaining == turns);
            await Task.Delay(1100);
            Verify("only surviving claw determines facing", Faces(SurroundedPower.Direction.Right));
            int remainingProtection = right.CurrentHp + right.Block;
            await ArrowCombat.Accelerate(context, arrow, 100);
            Verify("retargeted arrow actually hits Rocket", right.CurrentHp + right.Block < remainingProtection);
        }
        catch (Exception error)
        {
            rows.Add(new { name = "exception", pass = false, error = error.ToString() });
        }
        File.WriteAllText(output, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        void Verify(string name, bool pass) => rows.Add(new { name, pass });
    }
}
