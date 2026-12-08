using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_214")]
[ShoujoKageki.Core.V1.ShineCard(1)]
public sealed class JunnaCardU_CARD_214() : CatalogCard("U_CARD_214", 1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string CardsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 2)];

    internal override bool CanBeGeneratedAsKnowledgeMember => false;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;

    internal override Task OnPermanentShineDepleted(ShineDepletionContext context)
        => KnowledgeProgress.GrantFriends(context.Player, DynamicVars[CardsKey].IntValue);

    protected override void OnUpgrade() => DynamicVars[CardsKey].UpgradeValueBy(2);
}
