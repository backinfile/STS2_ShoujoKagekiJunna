using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_033")]
public sealed class JunnaCardU_CARD_033() : CatalogCard("U_CARD_033", 3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        if (creature.GetPower<JunnaTripleDamagePower>() == null)
            await PowerCmd.Apply<JunnaTripleDamagePower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
