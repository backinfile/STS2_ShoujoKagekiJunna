using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaCardU_CARD_343
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_343>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_344
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_344>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_344B
{
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => CatalogPower.Install<JunnaPowerU_CARD_344B>(this, context, play);

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_346
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_347
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        var arrows = ArrowCombat.WaitingFor(Owner).Select(arrow => arrow.Card)
            .Where(card => card.IsUpgradable).ToArray();
        if (arrows.Length == 0) return;
        if (IsUpgraded)
            CardCmd.Upgrade(arrows, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.HorizontalLayout);
        else
            CardCmd.Upgrade(Owner.RunState.Rng.CombatCardSelection.NextItem(arrows)!);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}

public sealed partial class JunnaCardU_CARD_348
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Draw);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard);
    }

    protected override void OnUpgrade() => ApplyCatalogUpgrade();
}
