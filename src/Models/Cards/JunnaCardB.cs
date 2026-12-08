using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_B")]
public sealed class JunnaCardB() : CatalogCard("B", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string DrawCountKey = "N0";
    private const string EnergyKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 1), new DynamicVar(EnergyKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
        await PlayerCmd.GainEnergy(DynamicVars[EnergyKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars[EnergyKey].UpgradeValueBy(1);
}
