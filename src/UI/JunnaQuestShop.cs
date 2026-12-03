using System.Reflection.Emit;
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
    [ThreadStatic]
    private static bool _rollingSkill;

    internal static bool IsRollingSkill => _rollingSkill;

    [HarmonyPatch(typeof(MerchantCardEntry), nameof(MerchantCardEntry.Populate))]
    private static class StockTask
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var factory = AccessTools.Method(typeof(CardFactory), nameof(CardFactory.CreateForMerchant),
                [typeof(Player), typeof(IEnumerable<CardModel>),
#if STS2_BETA
                    typeof(IEnumerable<CardModel>),
#endif
                    typeof(CardType)]);
            var create = AccessTools.Method(typeof(StockTask), nameof(CreateCard));
            var matcher = new CodeMatcher(instructions)
                .MatchStartForward(new CodeMatch(instruction => instruction.Calls(factory)))
                .ThrowIfInvalid("Merchant card type roll was not found.");
            var inventory = new CodeInstruction(
#if STS2_BETA
                OpCodes.Ldarg_1);
#else
                OpCodes.Ldarg_0);
#endif
            inventory.MoveLabelsFrom(matcher.Instruction).MoveBlocksFrom(matcher.Instruction);
            matcher.Set(OpCodes.Call, create).InsertAndAdvance(inventory);
#if !STS2_BETA
            matcher.Insert(new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(MerchantCardEntry), "_inventory")));
#endif
            return matcher.InstructionEnumeration();
        }

        private static CardCreationResult CreateCard(Player player, IEnumerable<CardModel> options,
#if STS2_BETA
            IEnumerable<CardModel> blacklist,
#endif
            CardType type, MerchantInventory? inventory)
        {
            var previousRoll = _rollingSkill;
            _rollingSkill = player.Character is Junna && type == CardType.Skill && inventory != null &&
                !inventory.CharacterCardEntries.Any(entry => entry.CreationResult?.Card is JunnaQuest);
            try
            {
                if (_rollingSkill) options = options.Concat(JunnaQuests.Available());
                return CardFactory.CreateForMerchant(player, options,
#if STS2_BETA
                    blacklist,
#endif
                    type);
            }
            finally
            {
                _rollingSkill = previousRoll;
            }
        }

        private static void Postfix(MerchantCardEntry __instance)
        {
            if (!__instance.IsOnSale && __instance.CreationResult?.Card is JunnaQuest)
                __instance.SetOnSale();
        }
    }
}
