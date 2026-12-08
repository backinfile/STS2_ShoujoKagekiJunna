namespace ShoujoKagekiJunna.Models;

internal enum CardTip { Knowledge, Arrow, Vulnerable, Weak, Retain, Energy, Meteor }
internal sealed class CardRuleDefinition
{
    internal IReadOnlyDictionary<string, string> Fields { get; init; } = new Dictionary<string, string>();
    internal CardTip[] Tips { get; init; } = [];
    internal CardTip[] UpgradedTips { get; init; } = [];
    internal string[] RelatedCards { get; init; } = [];
    internal string Field(string name) => Fields.GetValueOrDefault(name, name);
    internal bool HasTip(CardTip tip, bool upgraded) => (upgraded ? UpgradedTips : Tips).Contains(tip);
}
internal static partial class CardRules
{
    internal static CardRuleDefinition Get(string id) => Definitions[id];
}
