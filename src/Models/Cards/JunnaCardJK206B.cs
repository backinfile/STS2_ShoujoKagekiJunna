using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK206B")]
public sealed class JunnaCardJK206B() : CatalogCard("JK206B", 0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string CardsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        foreach (var selected in await ChooseCards(context, player.PlayerCombatState!.DrawPile.Cards.Where(CardCatalog.IsKnowledge), DynamicVars[CardsKey].IntValue))
            await CardPileCmd.Add(selected, PileType.Hand);
    }

    protected override void OnUpgrade() => DynamicVars[CardsKey].UpgradeValueBy(1);
}
