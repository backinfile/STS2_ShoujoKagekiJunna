using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JF13")]
[ShoujoKageki.Core.V1.ShineCard(6)]
public sealed class JunnaCardJF13() : CatalogCard("JF13", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust, CardKeyword.Innate];

    private const string DrawCountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new DynamicVar(DrawCountKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
