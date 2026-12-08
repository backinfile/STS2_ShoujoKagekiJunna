using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA145")]
public sealed class JunnaCardJA145() : CatalogCard("JA145", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;

    private const string TurnsKey = "N1";
    private const string AccelerationsKey = "N2";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new DynamicVar(TurnsKey, 1), new DynamicVar(AccelerationsKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        var rng = Owner.RunState.Rng.CombatCardSelection;
        for (int i = 0; i < DynamicVars[AccelerationsKey].IntValue; i++)
        {
            var arrows = ArrowCombat.WaitingFor(Owner).ToArray();
            if (arrows.Length == 0) break;
            await ArrowCombat.Accelerate(context, rng.NextItem(arrows)!, DynamicVars[TurnsKey].IntValue);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
        DynamicVars[AccelerationsKey].UpgradeValueBy(1);
    }
}
