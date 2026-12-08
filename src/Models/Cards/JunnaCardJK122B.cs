using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKageki.Core.V1;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK122B")]
[ShoujoKageki.Core.V1.ShineCard(3)]
public sealed class JunnaCardJK122B() : CatalogCard("JK122B", 1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;

    internal override Task OnPermanentShineDepleted(ShineDepletionContext context)
    {
        context.Player.PlayerCombatState?.RecalculateCardValues();
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
