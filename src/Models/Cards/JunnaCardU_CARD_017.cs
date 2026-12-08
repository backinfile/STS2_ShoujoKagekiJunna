using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_017")]
public sealed class JunnaCardU_CARD_017() : CatalogCard("U_CARD_017", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("CategoryDrawCount", CardTutors.CountHandCategories(this));
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        int count = CardTutors.CountHandCategories(this);
        if (count > 0) await CardPileCmd.Draw(context, count, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
