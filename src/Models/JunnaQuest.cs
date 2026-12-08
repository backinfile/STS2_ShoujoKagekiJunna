using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.CardPools;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.UI;

namespace ShoujoKagekiJunna.Models;

[Pool(typeof(TokenCardPool))]
public abstract class JunnaQuest(string id) : CatalogCard(id, -1, CardType.Quest, CardRarity.Quest, TargetType.None)
{
    private bool _completing;
    protected bool IsCompleting => _completing;

    // Only the canonical candidates count as common skills during the merchant draw.
    private bool IsShopCandidate => !IsMutable && JunnaQuestShop.IsRollingSkill;
    public sealed override CardType Type => IsShopCandidate ? CardType.Skill : base.Type;
    public sealed override CardRarity Rarity => IsShopCandidate ? CardRarity.Common : base.Rarity;

    public sealed override int MaxUpgradeLevel => 0;
    public sealed override HashSet<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];

    protected virtual string? QuestNoteKey => null;

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            var title = new LocString("gameplay_ui", "JUNNA.QUEST.title");
            var description = new LocString("gameplay_ui", "JUNNA.QUEST.description");
            yield return QuestNoteKey is { } key
                ? new HoverTip(title, description.GetFormattedText() + "\n" + new LocString("gameplay_ui", key).GetFormattedText())
                : new HoverTip(title, description);

            foreach (var tip in base.ExtraHoverTips) yield return tip;
        }
    }

    protected async Task Complete(Func<Task> reward)
    {
        if (_completing || Pile?.Type != PileType.Deck) return;
        _completing = true;
        try
        {
            await reward();
        }
        finally
        {
            _completing = false;
        }
    }
}
