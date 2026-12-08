using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.UI;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK82")]
public sealed class JunnaCardJK82() : CatalogCard("JK82", 0, CardType.Skill, CardRarity.Rare, TargetType.Self), ICardUpgradeReward
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string EnergyKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(EnergyKey, 2)];

    private const string RewardCardId = "JK82B";

    async Task ICardUpgradeReward.GrantUpgradeReward(int previous, int current)
    {
        using var single = KnowledgeCombat.SingleCard();
        var added = new List<CardPileAddResult>();
        for (int i = previous; i < current; i++)
        {
            if (Pile?.Type == PileType.Deck)
                added.Add(await CardPileCmd.Add(Owner.RunState.CreateCard(CardCatalog.Model(RewardCardId), Owner), PileType.Deck));
            else if (Owner.PlayerCombatState != null && !HasBeenRemovedFromState)
                await CardActions.Generate(Owner, RewardCardId, 1, PileType.Draw, CardPilePosition.Random);
        }
        if (!KnowledgeUpgradeAnimation.DeferPreview(this, added))
            await CardActions.PreviewAdded(added, PileType.Deck);
    }

    public override int MaxUpgradeLevel => int.MaxValue;
    protected override void OnUpgrade() => DynamicVars[EnergyKey].UpgradeValueBy(1);

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars[EnergyKey].IntValue, Owner);
    }
}
