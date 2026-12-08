using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

public abstract class JunnaArrowCard(string id, int cost, CardRarity rarity, TargetType target)
    : CatalogCard(id, cost, ArrowPile.ArrowType, rarity, target)
{
    public override CardType Type => Converted ? ArrowPayloadType : ArrowPile.ArrowType;
}

public abstract class CatalogCard(string id, int cost, CardType type, CardRarity rarity, TargetType target)
    : JunnaCard(cost, type, rarity, target, id), ShoujoKageki.Core.V1.IShineDepletionHandler
{
    public Task OnShineDepleted(ShoujoKageki.Core.V1.ShineDepletionContext context) => KnowledgeProgress.Depleted(this, context);
    internal virtual Task OnPermanentShineDepleted(ShoujoKageki.Core.V1.ShineDepletionContext context) => Task.CompletedTask;
    public CardDefinition Definition => CardCatalog.Get(DesignId);
    internal bool PrintedCostIsX => HasEnergyCostX;
    public bool Converted { get; private set; }
    internal virtual CardType ArrowPayloadType => CardType.Skill;
    internal virtual int HandArrowTurns => HandArrow.DefaultTurns;
    internal virtual bool LoopsAsArrow => false;
    public override CardType Type => Converted ? ArrowPayloadType : base.Type;

    internal static int CountDeckKnowledge(CardModel card) => card.IsMutable
        ? card.Owner?.Deck.Cards.Count(CardCatalog.IsKnowledge) ?? 0 : 0;

    public int Number(int index) => DynamicVars[Definition.Values[index].Name].IntValue;
    public int Value(string name, int fallback = 0)
    {
        string field = CardValueNames.Resolve(DesignId, name);
        return DynamicVars.TryGetValue(field, out var value) ? value.IntValue : fallback;
    }

    public void ConvertArrow()
    {
        AssertMutable();
        Converted = true;
        RemoveKeyword(JunnaKeywords.Arrow);
        EnergyCost.AddThisCombat(1);
        InvokeEnergyCostChanged();
    }
    public void SetGeneratedDamage(int damage)
    {
        AssertMutable();
        DynamicVars.Damage.BaseValue = damage;
    }
    protected Task<DamageResult[]> Attack(PlayerChoiceContext context, CardPlay play)
    {
        var attack = DynamicVars.TryGetValue(CalculatedDamageVar.defaultName, out var damage)
            ? DamageCmd.Attack((CalculatedDamageVar)damage)
            : DamageCmd.Attack(Value("Damage"));
        return CardEffects.DealDamage(this, context, play, attack, AttackHitCount.Read(this, play.Target));
    }

    protected Task Block(CardPlay play, int? amount = null)
        => CreatureCmd.GainBlock(Owner.Creature, amount ?? Value("Block"), ValueProp.Move, play);

    protected Task<CardModel[]> ChooseCards(PlayerChoiceContext context, IEnumerable<CardModel> cards, int count = 1, bool optional = false)
        => CardActions.Choose(context, this, cards, count, optional);

    protected async Task GainRetainedEnergy(PlayerChoiceContext context, int amount)
    {
        var combat = Owner.PlayerCombatState!;
        int before = combat.Energy;
        await PlayerCmd.GainEnergy(amount, Owner);
        await EnergyReserve.Add(context, this, Math.Max(0, combat.Energy - before));
    }
}
