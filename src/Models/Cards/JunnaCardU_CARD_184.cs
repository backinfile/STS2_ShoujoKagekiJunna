using System.Runtime.CompilerServices;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_184")]
public sealed class JunnaCardU_CARD_184() : CatalogCard("U_CARD_184", 4, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string DiscountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new DynamicVar(DiscountKey, 1)];

    private static readonly ConditionalWeakTable<PlayerCombatState, HashSet<int>> PlayedCosts = new();

    internal static void ResetCosts() => PlayedCosts.Clear();

    internal static void RecordCost(PlayerCombatState combat, int cost)
    {
        if (!PlayedCosts.GetOrCreateValue(combat).Add(cost)) return;
        foreach (var card in combat.AllCards.OfType<JunnaCardU_CARD_184>())
            card.InvokeEnergyCostChanged();
    }

    internal bool TryDiscount(decimal original, out decimal modified)
    {
        modified = original;
        if (Owner?.PlayerCombatState is not { } combat || !PlayedCosts.TryGetValue(combat, out var costs)) return false;
        modified = Math.Max(0, original - costs.Count * DynamicVars[DiscountKey].IntValue);
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
        => await Attack(context, CardActions.ResolveTarget(play));

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}
