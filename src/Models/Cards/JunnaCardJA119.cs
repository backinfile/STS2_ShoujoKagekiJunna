using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA119")]
public sealed class JunnaCardJA119() : CatalogCard("JA119", 0, CardType.Skill, CardRarity.Token, TargetType.None)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust, CardKeyword.Ethereal];

    private const string TurnsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(TurnsKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardChoices.AccelerateTargets(context, this, DynamicVars[TurnsKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
        RemoveKeyword(CardKeyword.Ethereal);
    }
}
