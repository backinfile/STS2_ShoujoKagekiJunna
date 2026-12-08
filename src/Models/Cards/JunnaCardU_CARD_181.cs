using System.Runtime.CompilerServices;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_181")]
public sealed class JunnaCardU_CARD_181() : JunnaArrowCard("U_CARD_181", 0, CardRarity.Rare, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string AccelerationKey = "N2";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(50, ValueProp.Move), new DynamicVar("N1", 0), new DynamicVar(AccelerationKey, 1), new DynamicVar("Turns", 6)];

    private static readonly ConditionalWeakTable<CardPlay, ArrowDeployment[]> Pending = new();

    internal static void ResetPending() => Pending.Clear();

    internal static void RememberFollowers(CardPlay play, int cost)
    {
        if (play.Card.EnergyCost.CostsX || cost != 0) return;
        var waiting = ArrowCombat.WaitingFor(play.Card.Owner)
            .Where(arrow => arrow.Card is JunnaCardU_CARD_181 && arrow.Card != play.Card).ToArray();
        if (waiting.Length > 0) Pending.Add(play, waiting);
    }

    internal static async Task AccelerateFollowers(PlayerChoiceContext context, CardPlay play)
    {
        if (!Pending.TryGetValue(play, out var waiting)) return;
        Pending.Remove(play);
        foreach (var arrow in waiting)
            await ArrowCombat.Accelerate(context, arrow, arrow.Card.DynamicVars[AccelerationKey].IntValue);
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => await Attack(context, CardActions.ResolveTarget(play));

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10);
}
