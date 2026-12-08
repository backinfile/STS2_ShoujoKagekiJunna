using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK260_POWER")]
public sealed class JunnaPowerJK260() : CardGrantPower("JK260")
{
    protected override int StackAmount() => Sum(JunnaCardJK260.AmountKey);

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJK260.AmountKey)))];

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsKnowledge(play.Card) || !grant.Take(1)) return;
        Flash();
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(
                                context, Owner, grant.V(JunnaCardJK260.AmountKey), Owner, grant.Card);
    }

    protected override int? RemainingTriggers => _grants.Count(grant =>
        grant.Turn != Owner.Player!.PlayerCombatState!.TurnNumber || grant.Used == 0);
}
