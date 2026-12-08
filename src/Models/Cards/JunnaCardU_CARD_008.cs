using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_008")]
public sealed class JunnaCardU_CARD_008() : CatalogCard("U_CARD_008", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 1)];

    internal override bool CanBeGeneratedAsKnowledgeMember => false;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var previous = Owner.Creature.GetPower<JunnaPowerU_CARD_008>()?.Amount ?? 0;
        var power = await PowerCmd.Apply<JunnaPowerU_CARD_008>(context, Owner.Creature, 1, Owner.Creature, this);
        if (power != null && power.Amount > previous && Owner.Creature.GetPower<JunnaPowerU_CARD_008>() == power) KnowledgeProgress.RegisterStory(Owner);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
