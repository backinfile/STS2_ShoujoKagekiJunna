using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_LIGHT_THE_WAY_POWER")]
public sealed class JunnaLightTheWayPower : CustomPowerModel
{
    private const int MinimumCost = 2;
    private bool _checkingCostWithoutDiscount;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/ENERGY_RESERVE.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool eligible = !_checkingCostWithoutDiscount && originalCost >= MinimumCost && CanDiscount(card);
        modifiedCost = eligible ? 0 : originalCost;
        return eligible;
    }

    public override async Task BeforeCardPlayed(CardPlay play)
    {
        var card = play.Card;
        if (!play.IsFirstInSeries || !CanDiscount(card) || card.EnergyCost.GetWithModifiers(CostModifiers.All) != 0)
            return;

        int originalCost;
        _checkingCostWithoutDiscount = true;
        try
        {
            originalCost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
        }
        finally
        {
            _checkingCostWithoutDiscount = false;
        }
        if (originalCost < MinimumCost) return;

        // Preserve the paid price through the play hooks after spending this use.
        card.EnergyCost.SetUntilPlayed(0, reduceOnly: true);
        await PowerCmd.Decrement(this);
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource) => RefreshHandCosts();
    public override Task AfterRemoved(Creature owner) => RefreshHandCosts();
    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
        => participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;

    private bool CanDiscount(CardModel card)
        => card.Owner?.Creature == Owner && !card.EnergyCost.CostsX && card.Pile?.Type is PileType.Hand or PileType.Play;

    private Task RefreshHandCosts()
    {
        if (Owner.Player?.PlayerCombatState is { } combat)
            foreach (var card in combat.Hand.Cards)
                card.InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }
}
