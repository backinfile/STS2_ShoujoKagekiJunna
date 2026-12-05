using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_286
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_286>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_287
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_287>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_288
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => await Attack(context, CardActions.ResolveTarget(play));

    internal override Task OnPermanentShineDepleted(ShineDepletionContext context)
    {
        ReturningShine.Record(context);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
