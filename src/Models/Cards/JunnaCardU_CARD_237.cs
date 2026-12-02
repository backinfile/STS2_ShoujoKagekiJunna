using MegaCrit.Sts2.Core.Commands;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_237
{
    internal int RequiredDeckSize => Value("DeckSize");

    internal Task CompleteDeckGoal() => Complete(async () =>
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, Value("MaxHp"));
        PlayerCmd.CompleteQuest(this);
        await CardPileCmd.RemoveFromDeck(this, showPreview: false);
    });
}
