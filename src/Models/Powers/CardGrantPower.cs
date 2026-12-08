using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public abstract partial class CardGrantPower(string designId) : CatalogPower(designId)
{
    protected sealed class Grant(CatalogCard card, CardPlay installedBy, int xValue)
    {
        public readonly CatalogCard Card = card;
        public readonly CardPlay InstalledBy = installedBy;
        public readonly int XValue = xValue;
        public int BaseHits => Card.PrintedCostIsX ? XValue : 1;
        public int Turn = -1;
        public int Used;
        public int CycleIndex;
        internal Grant Copy() => new(ShoujoKageki.Core.V1.CardCopies.Snapshot(Card), InstalledBy, XValue)
        { Turn = Turn, Used = Used, CycleIndex = CycleIndex };
        public int V(string field) => Card.DynamicVars[field].IntValue;
        public bool Take(int limit)
        {
            int turn = Card.Owner.PlayerCombatState!.TurnNumber;
            if (Turn != turn) { Turn = turn; Used = 0; }
            if (Used >= limit) return false;
            Used++;
            return true;
        }
    }
    protected List<Grant> _grants = [];
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _grants = _grants.Select(grant => grant.Copy()).ToList();
    }

    public static async Task Install<T>(CatalogCard card, PlayerChoiceContext context, CardPlay play) where T : CardGrantPower
    {
        var canonical = ModelDb.Power<T>();
        var existing = card.Owner.Creature.GetPower<T>();
        if (canonical.StackType == PowerStackType.Single && existing != null)
            return;
        var power = existing ?? (T)canonical.ToMutable();
        int previous = power.Amount;
        int xValue = card.PrintedCostIsX ? card.ResolveEnergyXValue() : 0;
        var snapshot = ShoujoKageki.Core.V1.CardCopies.Snapshot(card);
        var grant = new Grant(snapshot, play, xValue);
        power._grants.Add(grant);
        if (existing != null) power.RefreshDescription();
        try
        {
            await PowerCmd.Apply(context, power, card.Owner.Creature, power.AmountPerGrant(grant), card.Owner.Creature, card);
            if (card.Owner.Creature.GetPower<T>() == power && power.Amount > previous)
                power.Installed(card);
        }
        finally
        {
            if (power.Amount <= previous) power._grants.Remove(grant);
            if (card.Owner.Creature.GetPower<T>() == power) power.Synchronize();
        }
    }
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (_grants.Count > 0) Synchronize();
        return Task.CompletedTask;
    }
    protected virtual int AmountPerGrant(Grant grant) => 1;
    protected virtual void Installed(CatalogCard card) { }

    protected async Task Block(int amount)
        => await CreatureCmd.GainBlock(Owner, amount, ValueProp.Unpowered, null);
}
