using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_237")]
public sealed class JunnaCardU_CARD_237() : JunnaQuest("U_CARD_237")
{
    private const string DeckSizeKey = "N0";
    private const string MaxHpKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DeckSizeKey, 25), new DynamicVar(MaxHpKey, 5)];

    internal int RequiredDeckSize => DynamicVars[DeckSizeKey].IntValue;

    internal Task CompleteDeckGoal() => Complete(async () =>
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars[MaxHpKey].IntValue);
        PlayerCmd.CompleteQuest(this);
        await CardPileCmd.RemoveFromDeck(this, showPreview: false);
    });
}
