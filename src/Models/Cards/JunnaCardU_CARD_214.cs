using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_214
{
    internal override bool CanBeGeneratedAsKnowledgeMember => false;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;

    internal override Task OnPermanentShineDepleted(ShineDepletionContext context)
        => KnowledgeProgress.GrantFriends(context.Player, Value("Cards"));

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
