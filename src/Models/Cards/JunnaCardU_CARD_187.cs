using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_187")]
public sealed class JunnaCardU_CARD_187() : CatalogCard("U_CARD_187", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string AdroitKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Unpowered), new DynamicVar(AdroitKey, 4)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. base.ExtraHoverTips, .. HoverTipFactory.FromEnchantment<Adroit>(DynamicVars[AdroitKey].IntValue)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardActions.Fly(context, Owner, DynamicVars.Damage.IntValue);
        int amount = DynamicVars[AdroitKey].IntValue;
        var enchantment = ModelDb.Enchantment<Adroit>();
        foreach (var meteor in ArrowCombat.WaitingFor(Owner).Where(arrow => arrow.Card is JunnaCardJA81B))
        {
            var card = meteor.Card;
            if (card.Enchantment is Adroit existing)
            {
                existing.Amount += amount;
                card.FinalizeUpgradeInternal();
            }
            else if (enchantment.CanEnchant(card))
                CardCmd.Enchant<Adroit>(card, amount);

            if (card.Enchantment is Adroit applied)
                for (int index = 0; index < meteor.PlayCount; index++)
                    meteor.DeferEnchantment(index, applied);
        }
    }

    protected override void OnUpgrade() => DynamicVars[AdroitKey].UpgradeValueBy(2);
}
