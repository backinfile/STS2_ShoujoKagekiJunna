using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_278")]
public sealed class JunnaCardU_CARD_278() : CatalogCard("U_CARD_278", 0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("ExtraCards", 0), new DynamicVar("Turns", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var draw = Owner.PlayerCombatState!.DrawPile;
        var original = draw.Cards.ToArray();
        int count = SelectionCount(ResolveEnergyXValue(), original.Length);
        if (count == 0) return;

        int turns = DynamicVars["Turns"].IntValue;
        var prefs = new CardSelectorPrefs(CardChoices.Prompt(this, count), count);
        var selected = await CardSelectCmd.FromCombatPile(context, draw, Owner, prefs, filter: static _ => true);
        await CardExecution.PlayStaged(selected.Where(card => card.Pile == draw).ToArray(),
            card => HandArrow.Play(context, card, turns), Restore);

        async Task Restore(IReadOnlyList<CardModel> unplayed)
        {
            if (unplayed.Count == 0) return;
            // Restore from the end so each recovered card can be inserted before its next surviving neighbor.
            foreach (var card in original.AsEnumerable().Reverse().Where(unplayed.Contains))
            {
                var result = await CardPileCmd.Add(card, draw, CardPilePosition.Bottom);
                if (!result.success || result.cardAdded.Pile != draw) continue;
                var next = original.Skip(Array.IndexOf(original, card) + 1)
                    .FirstOrDefault(candidate => candidate.Pile == draw);
                if (next == null) continue;
                draw.RemoveInternal(result.cardAdded, silent: true);
                draw.AddInternal(result.cardAdded, draw.Cards.ToList().IndexOf(next), silent: true);
                draw.InvokeContentsChanged();
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars["ExtraCards"].UpgradeValueBy(1);

    private int SelectionCount(int x, int available) =>
        Math.Clamp(x + DynamicVars["ExtraCards"].IntValue, 0, available);
}
