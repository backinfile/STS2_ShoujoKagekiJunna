using System.Reflection;
using System.Text.Json;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

// BaseLib normally assigns these enum values at game startup.
ArrowPile.ArrowType = (CardType)900;
JunnaKeywords.Knowledge = (CardKeyword)901;
JunnaKeywords.Arrow = (CardKeyword)902;
JunnaKeywords.ChainKnowledge = (CardKeyword)903;
var assembly = typeof(JunnaCard).Assembly;
using var stream = assembly.GetManifestResourceStream("Junna.CardPool")!;
using var pool = JsonDocument.Parse(stream);
var definitions = pool.RootElement.GetProperty("cards").EnumerateArray()
    .Concat(pool.RootElement.GetProperty("legacyCards").EnumerateArray())
    .Select(entry => entry.Deserialize<CardDefinition>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!);
int count = 0;
foreach (var definition in definitions)
{
    var card = (CardModel)Activator.CreateInstance(assembly.GetType("ShoujoKagekiJunna.Models." + definition.ClassName, true)!)!;
    SetMutable(card);
    var keys = new (CardKeyword Keyword, bool Base, bool Upgraded)[]
    {
        (CardKeyword.Exhaust, definition.Exhaust, definition.UpgradedExhaust),
        (CardKeyword.Retain, definition.Retain, definition.UpgradedRetain),
        (CardKeyword.Innate, definition.Innate, definition.UpgradedInnate),
        (CardKeyword.Ethereal, definition.Ethereal, definition.UpgradedEthereal)
    };
    Check(card.Type == definition.CardType && card.Rarity == definition.CardRarity, definition.Id + " type/rarity");
    // The acceleration choice is resolved through its own screen instead of the engine target selector.
    Check(card.TargetType == (definition.Id == "JA119" ? TargetType.None : definition.TargetType), definition.Id + " target");
    Check(card.EnergyCost.CostsX == definition.CostsX, definition.Id + " energy type");
    if (!definition.CostsX)
        Check(card.EnergyCost.GetWithModifiers(CostModifiers.None) == definition.Cost, definition.Id + " starting cost");
    foreach (var value in definition.Values)
        Check(card.DynamicVars[value.Name].BaseValue == value.Base, definition.Id + " base " + value.Name);
    foreach (var key in keys)
        Check(card.Keywords.Contains(key.Keyword) == key.Base, definition.Id + " base " + key.Keyword);
    count++;
    if (card.MaxUpgradeLevel == 0) continue;

    // Toggle every unchanged keyword from outside. An upgrade must preserve both grants and removals.
    foreach (var key in keys.Where(k => k.Base == k.Upgraded))
    {
        if (key.Base) card.RemoveKeyword(key.Keyword);
        else card.AddKeyword(key.Keyword);
    }
    card.UpgradeInternal();
    card.FinalizeUpgradeInternal();
    foreach (var key in keys)
        Check(card.Keywords.Contains(key.Keyword) == (key.Base == key.Upgraded ? !key.Base : key.Upgraded),
            definition.Id + " upgraded " + key.Keyword);
    if (!definition.CostsX)
        Check(card.EnergyCost.GetWithModifiers(CostModifiers.None) == definition.UpgradedCost, definition.Id + " upgraded cost");
    foreach (var value in definition.Values)
        Check(card.DynamicVars[value.Name].BaseValue == value.Upgraded, definition.Id + " upgraded " + value.Name);
}

var helm = new JunnaCardJK32();
var steady = new Steady();
SetMutable(helm);
SetMutable(steady);
helm.EnchantInternal(steady, 1);
steady.ModifyCard();
Check(helm.ShouldRetainThisTurn, "Steady applies Retain");
helm.UpgradeInternal();
helm.FinalizeUpgradeInternal();
Check(helm.Enchantment == steady && helm.ShouldRetainThisTurn && helm.Value("DrawCount") == 2,
    "Steady still retains the upgraded Helm");
Console.WriteLine($"PASS: {count} card definitions, upgrade deltas, external keywords, and Steady on Helm.");

static void SetMutable(AbstractModel model)
    => typeof(AbstractModel).GetProperty(nameof(AbstractModel.IsMutable))!.SetValue(model, true);

static void Check(bool condition, string label)
{
    if (!condition) throw new InvalidOperationException(label);
}
