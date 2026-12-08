using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_320")]
public sealed class JunnaCardU_CARD_320() : CatalogCard("U_CARD_320", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string TurnsKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new DynamicVar(TurnsKey, 2), new DynamicVar("N2", 50)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<JunnaArrowExposurePower>(context, target, DynamicVars[TurnsKey].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[TurnsKey].UpgradeValueBy(1);
}
