using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA65")]
public sealed class JunnaCardJA65() : JunnaArrowCard("JA65", 1, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 1), new DynamicVar("Turns", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        foreach (var selected in await ChooseCards(context, player.PlayerCombatState!.DrawPile.Cards.Where(CardCatalog.IsArrow)))
            await CardActions.FreePlay(context, selected);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
