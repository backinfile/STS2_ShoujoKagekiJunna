using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_010_POWER")]
public sealed class JunnaPowerU_CARD_010() : CardGrantPower("U_CARD_010")
{
    protected override IEnumerable<string> DescribeGrants() =>
        Groups(grant => grant.CycleIndex, group => Format(
                ("Category", new LocString("cards", CategoryTitles[group.Key]).GetFormattedText()),
                ("Amount", group.Sum(g => g.V(JunnaCardU_CARD_010.DrawCountKey)))));

    private static readonly int[] Categories = [1, 0, 2];
    private static readonly string[] CategoryTitles = ["JUNNA_PREPARE_KNOWLEDGE.title", "JUNNA_PREPARE_ARROWS.title", "JUNNA_PREPARE_SHINE.title"];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        var combat = player.PlayerCombatState!;
        foreach (var phase in _grants.GroupBy(grant => grant.CycleIndex))
        {
            var grants = phase.Where(grant => grant.Take(1)).ToArray();
            if (grants.Length == 0) continue;

            foreach (var grant in grants) grant.CycleIndex = (phase.Key + 1) % Categories.Length;
            Synchronize();
            Flash();

            int room = CardPile.MaxCardsInHand - combat.Hand.Cards.Count;
            if (room <= 0) continue;
            var candidates = combat.DrawPile.Cards.Where(card => CardTutors.Matches(card, Categories[phase.Key])).ToArray();
            int count = Math.Min(grants.Sum(grant => grant.V(JunnaCardU_CARD_010.DrawCountKey)), Math.Min(room, candidates.Length));
            if (count <= 0) continue;

            var source = grants[0].Card;
            var prompt = CardChoices.Prompt(source, count);
            prompt.Add("Category", new LocString("cards", CategoryTitles[phase.Key]));
            foreach (var selected in await CardActions.Choose(context, source, candidates, count, prompt: prompt))
                await CardPileCmd.Add(selected, PileType.Hand);
        }
    }
}
