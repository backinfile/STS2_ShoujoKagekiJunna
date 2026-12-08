using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_186")]
public sealed class JunnaCardU_CARD_186() : CatalogCard("U_CARD_186", 1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string CardsKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsKey, 3), new DamageVar(8, ValueProp.Unpowered)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        for (int i = 0; i < DynamicVars[CardsKey].IntValue; i++)
            await CardActions.Fly(context, Owner, DynamicVars.Damage.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars[CardsKey].UpgradeValueBy(1);
}
