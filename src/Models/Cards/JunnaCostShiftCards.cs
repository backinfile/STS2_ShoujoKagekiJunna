using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_240
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        CatalogPower.Install<JunnaPowerU_CARD_240>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_241
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        await Attack(context, CardActions.ResolveTarget(play));

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_241B
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        if (!play.IsLastInSeries || CombatManager.Instance.IsOverOrEnding ||
            ArrowCombat.Find(this) is not { ExhaustsWhenResolved: false }) return;

        var replacement = CardCatalog.Create("U_CARD_241", Owner);
        if (IsUpgraded) CardCmd.Upgrade(replacement);
        var transformed = await CardCmd.Transform(this, replacement, CardPreviewStyle.None);
        if (transformed is { success: true } result)
            await CardPileCmd.Add(result.cardAdded, PileType.Hand, CardPilePosition.Bottom);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_243
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        CatalogPower.Install<JunnaPowerU_CARD_243>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_260
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        CostChanges.SetFixed(this, Value("NewCost"));
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
