using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_240_POWER")]
public sealed class JunnaPowerU_CARD_240() : CardGrantPower("U_CARD_240")
{
    protected override int StackAmount() => _grants.Sum(grant =>
        checked((int)Math.Floor(Math.Max(0m, grant.V("Damage"))) * grant.BaseHits));

    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("Damage", StackAmount()))];

    protected override string IconId => "JA105";

    protected override async Task CardPlayed(Grant grant, PlayerChoiceContext context, CardPlay play)
    {
        if (!ShoujoKageki.Core.V1.Shine.IsShineCard(play.Card)) return;
        Flash();
        await CreatureCmd.Damage(context, Owner.CombatState!.HittableEnemies, grant.V("Damage"),
            ValueProp.Unpowered, Owner);
    }
}
