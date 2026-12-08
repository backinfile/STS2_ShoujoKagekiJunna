using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK49B")]
public sealed class JunnaCardJK49B() : CatalogCard("JK49B", 0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string DrawCountKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars[DrawCountKey].UpgradeValueBy(1);
}
