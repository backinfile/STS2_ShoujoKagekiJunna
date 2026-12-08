using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK32_POWER")]
public sealed class JunnaPowerJK32() : CardGrantPower("JK32")
{
    protected override int StackAmount() => _grants.Sum(grant => ((JunnaCardJK32)grant.Card).DrawCount);
    protected override IEnumerable<string> DescribeGrants() => [Format(("Amount", StackAmount()))];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        foreach (var grant in _grants.ToArray())
            await CardPileCmd.Draw(context, ((JunnaCardJK32)grant.Card).DrawCount, player);
    }
}
