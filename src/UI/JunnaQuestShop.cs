using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.UI;

internal static class JunnaQuestShop
{
    private const int SecondSkillSlot = 3;

#if STS2_BETA
    [HarmonyPatch(typeof(MerchantInventory), "GetDefaultCharacterCardEntries")]
    private static class StockTask
    {
        private static void Postfix(Player player, List<MerchantCardEntry> __result)
        {
            if (player.Character is not Junna || JunnaQuests.Available() is not { Length: > 0 } options) return;
            __result[SecondSkillSlot] = new MerchantCardEntry(player, options, CardRarity.Quest);
        }
    }
#else
    [HarmonyPatch(typeof(MerchantInventory), "PopulateCharacterCardEntries")]
    private static class StockTask
    {
        private static void Postfix(MerchantInventory __instance, List<MerchantCardEntry> ____characterCardEntries)
        {
            var player = __instance.Player;
            if (player.Character is not Junna || JunnaQuests.Available() is not { Length: > 0 } options) return;
            var task = new MerchantCardEntry(player, __instance, options, CardRarity.Quest);
            task.Populate();
            ____characterCardEntries[SecondSkillSlot] = task;
        }
    }
#endif

    [HarmonyPatch(typeof(CardFactory), nameof(CardFactory.CreateForMerchant), [typeof(Player), typeof(IEnumerable<CardModel>),
#if STS2_BETA
        typeof(IEnumerable<CardModel>),
#endif
        typeof(CardRarity)])]
    private static class SelectTask
    {
        private static bool Prefix(Player player, IEnumerable<CardModel> options, CardRarity rarity,
            ref CardCreationResult __result)
        {
            if (rarity != CardRarity.Quest || player.Character is not Junna) return true;

            // Use the dedicated catalog and the shop RNG. Ordinary card creation filters out tasks.
            var tasks = options.OfType<JunnaQuest>().ToArray();
            if (tasks.Length == 0) return true;
            __result = new CardCreationResult(player.RunState.CreateCard(player.PlayerRng.Shops.NextItem(tasks)!, player));
            return false;
        }
    }

    [HarmonyPatch(typeof(MerchantCardEntry), nameof(MerchantCardEntry.Populate))]
    private static class TaskDiscount
    {
        private static void Postfix(MerchantCardEntry __instance)
        {
            if (!__instance.IsOnSale && __instance.CreationResult?.Card is JunnaQuest)
                __instance.SetOnSale();
        }
    }
}
