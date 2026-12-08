using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public abstract partial class CardGrantPower
{
    public override int DisplayAmount => _grants.Count == 0 ? Amount : StackAmount();
    protected virtual bool UsesNativeDescription => false;
    protected override string SmartDescriptionLocKey => UsesNativeDescription
        ? base.SmartDescriptionLocKey : "JUNNA_CATALOG.smartDescription";
    protected override IEnumerable<DynamicVar> CanonicalVars => UsesNativeDescription
        ? base.CanonicalVars : [new StringVar("Effects", Description.GetFormattedText())];

    protected virtual int StackAmount() => _grants.Count;

    private void RefreshDescription()
    {
        if (!UsesNativeDescription) ((StringVar)DynamicVars["Effects"]).StringValue = RenderEffects();
    }

    protected void Synchronize()
    {
        RefreshDescription();
        InvokeDisplayAmountChanged();
    }

    protected virtual int? RemainingTriggers => null;

    protected virtual IEnumerable<string> DescribeGrants() => [];

    protected string Format(params (string Name, object Value)[] values)
    {
        var text = new LocString("powers", Id.Entry + ".smartDescription");
        foreach (var (name, value) in values) text.AddObj(name, value);
        return text.GetFormattedText();
    }

    protected static string Repetition(int count)
    {
        if (count == 1) return "";
        var text = new LocString("powers", "JUNNA_CATALOG.repetition");
        text.Add("Amount", count);
        return text.GetFormattedText();
    }

    protected int Sum(string field) => _grants.Sum(grant => grant.V(field));
    protected IEnumerable<string> Groups<TKey>(Func<Grant, TKey> key, Func<IGrouping<TKey, Grant>, string> render)
        => _grants.GroupBy(key).Select(render);

    private string RenderEffects()
    {
        var lines = DescribeGrants();
        if (RemainingTriggers is { } remaining)
        {
            var progress = new LocString("powers", "JUNNA_CATALOG.remainingTriggers");
            progress.Add("Amount", remaining);
            lines = lines.Append(progress.GetFormattedText());
        }
        return string.Join("\n", lines);
    }
}
