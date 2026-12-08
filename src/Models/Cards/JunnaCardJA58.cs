using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA58")]
public sealed class JunnaCardJA58() : JunnaArrowCard("JA58", 0, CardRarity.Uncommon, TargetType.AllEnemies)
{
    private const string DebuffKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DebuffKey, 3), new DynamicVar("Turns", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        var debuffTargets = Owner.Creature.CombatState!.HittableEnemies.Where(enemy => enemy.IsAlive).ToArray();
        foreach (var enemy in debuffTargets)
        {
            await PowerCmd.Apply<VulnerablePower>(context, enemy, DynamicVars[DebuffKey].IntValue, player.Creature, this);
            await PowerCmd.Apply<WeakPower>(context, enemy, DynamicVars[DebuffKey].IntValue, player.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars[DebuffKey].UpgradeValueBy(2);
}
