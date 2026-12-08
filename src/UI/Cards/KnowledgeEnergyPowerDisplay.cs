using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

[HarmonyPatch(typeof(NPower), "RefreshAmount")]
internal static class KnowledgeEnergyPowerDisplay
{
    private static void Postfix(PowerModel? ____model, MegaLabel ____amountLabel)
    {
        if (____model is JunnaPowerU_CARD_206 power)
            ____amountLabel.SetTextAutoSize($"{power.Amount} · {power.CardsLeft}");
    }
}
