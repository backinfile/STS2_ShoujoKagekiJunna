using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA144_POWER")]
public sealed class JunnaPowerJA144() : CardGrantPower("JA144")
{
    protected override int StackAmount() => Sum(JunnaCardJA144.CardsKey);

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Amount", Sum(JunnaCardJA144.CardsKey)))];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;
        foreach (var grant in _grants.ToArray())
        {
            Flash();
            await CardActions.Generate(player, "JA119", grant.V(JunnaCardJA144.CardsKey), PileType.Hand, CardPilePosition.Bottom);
        }
    }
}
