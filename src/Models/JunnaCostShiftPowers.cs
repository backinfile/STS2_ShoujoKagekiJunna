using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public sealed partial class JunnaPowerU_CARD_240
{
    protected override string IconId => "JA105";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!ShoujoKageki.Core.V1.Shine.IsShineCard(play.Card)) return;
        Flash();
        await CreatureCmd.Damage(context, Owner.CombatState!.HittableEnemies, grant.V("Damage"),
            ValueProp.Unpowered, Owner);
    }
}

public sealed partial class JunnaPowerU_CARD_243
{
    protected override string IconId => "JH19";

    protected override async Task AfterPlay(PlayerChoiceContext context, CardPlay play)
    {
        int copies = _grants.Count(grant => !ReferenceEquals(play, grant.InstalledBy));
        if (copies == 0) return;

        var previous = CombatManager.Instance.History.CardPlaysStarted
            .TakeWhile(entry => !ReferenceEquals(entry.CardPlay, play))
            .Select(entry => entry.CardPlay)
            .LastOrDefault(entry => entry.IsFirstInSeries && entry.Card.Owner == play.Card.Owner);
        if (previous == null) return;
        int difference = Math.Abs(play.Resources.EnergyValue - previous.Resources.EnergyValue);
        if (difference == 0) return;

        Flash();
        await CreatureCmd.Damage(context, Owner.CombatState!.HittableEnemies, copies * difference,
            ValueProp.Unpowered, Owner);
    }
}
