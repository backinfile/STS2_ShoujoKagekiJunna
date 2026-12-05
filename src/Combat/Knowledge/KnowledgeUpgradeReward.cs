using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using BaseLib.Utils.Attributes;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

public sealed class KnowledgeUpgradeReward(Player player) : Reward(player)
{
    protected override RewardType RewardType => JunnaRewardTypes.KnowledgeUpgrade;
    public override int RewardsSetIndex => 8;
    public override bool IsPopulated => true;
    protected override string IconPath => ImageHelper.GetImagePath("ui/reward_screen/reward_icon_card_upgrade.png");
    public override LocString Description => new("gameplay_ui", "JUNNA.KNOWLEDGE_UPGRADE_REWARD");
    public override void Populate() { }
    public override void MarkContentAsSeen() { }

    internal static async Task Register(ShineDepletionContext context)
    {
        var player = context.Player;
        if (player.RunState.CurrentRoom is not CombatRoom room) return;
        room.AddExtraReward(player, new KnowledgeUpgradeReward(player));
        await PowerCmd.Apply<JunnaPendingKnowledgeUpgradePower>(
            context.ChoiceContext ?? new BlockingPlayerChoiceContext(), player.Creature, 1, player.Creature, context.Card);
    }

    protected override async Task<bool> OnSelect()
    {
        var candidates = Player.Deck.Cards.Where(c => c.IsUpgradable && CardCatalog.IsKnowledge(c)).ToArray();
        if (candidates.Length == 0) return false;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1)
        { Cancelable = true, RequireManualConfirmation = true };
        var selected = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), candidates, Player, prefs)).ToArray();
        if (selected.Length == 0) return false;
        await CardUpgrades.Upgrade(selected, CardPreviewStyle.HorizontalLayout);
        return true;
    }

    public override SerializableReward ToSerializable() => new() { RewardType = RewardType };

    [HarmonyPatch(typeof(Reward), nameof(Reward.FromSerializable))]
    private static class Restore
    {
        private static bool Prefix(SerializableReward save, Player player, ref Reward __result)
        {
            if (save.RewardType != JunnaRewardTypes.KnowledgeUpgrade) return true;
            __result = new KnowledgeUpgradeReward(player);
            return false;
        }
    }
}

[CustomID("JUNNA_PENDING_KNOWLEDGE_UPGRADE_POWER")]
public sealed class JunnaPendingKnowledgeUpgradePower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/JK27.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
}
