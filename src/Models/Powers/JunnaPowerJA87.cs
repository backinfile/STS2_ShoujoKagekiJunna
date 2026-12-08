using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA87_POWER")]
public sealed class JunnaPowerJA87() : CardGrantPower("JA87")
{
    protected override int StackAmount() => Amount;

    protected override bool UsesNativeDescription => true;

    protected override int AmountPerGrant(Grant grant) => grant.V(JunnaCardJA87.CardsKey);

    public override Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext context, Player player)
        => player == Owner.Player && _grants.Count > 0 && Amount > 0
            ? HandArrow.Select(context, _grants[0].Card, Amount, optional: true)
            : Task.CompletedTask;
}
