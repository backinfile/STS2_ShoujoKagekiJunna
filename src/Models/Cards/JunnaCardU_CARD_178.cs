using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_178")]
public sealed class JunnaCardU_CARD_178() : CatalogCard("U_CARD_178", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string CardsKey = "N1";
    private const string ArrowTurnsKey = "N2";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new DynamicVar(CardsKey, 1), new DynamicVar(ArrowTurnsKey, 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, CardActions.ResolveTarget(play));
        if (CombatManager.Instance.IsOverOrEnding) return;
        var discard = Owner.PlayerCombatState!.DiscardPile;
        var selected = await ChooseCards(context, discard.Cards, DynamicVars[CardsKey].IntValue);
        foreach (var card in selected)
            if (card.Pile == discard)
                await HandArrow.Play(context, card, DynamicVars[ArrowTurnsKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
