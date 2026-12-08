using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_279")]
public sealed class JunnaCardU_CARD_279() : CatalogCard("U_CARD_279", 0, CardType.Skill, CardRarity.Uncommon, TargetType.None)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust, CardKeyword.Retain];

    private const string TurnsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(TurnsKey, 1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CardChoices.AccelerateTargets(context, this, DynamicVars[TurnsKey].IntValue);

    protected override void OnUpgrade() => DynamicVars[TurnsKey].UpgradeValueBy(1);
}
