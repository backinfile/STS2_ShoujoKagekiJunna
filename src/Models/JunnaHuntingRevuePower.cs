using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_HUNTING_REVUE_POWER")]
public sealed class JunnaHuntingRevuePower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/U_CARD_208.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    internal static async Task OnEnemyLocked(PlayerChoiceContext context, Creature target, CardModel arrow)
    {
        var applier = arrow.Owner.Creature;
        var mark = target.Powers.OfType<JunnaHuntingRevuePower>().FirstOrDefault(power => power.Applier == applier);
        if (mark == null) return;

        int applications = mark.Amount;
        for (int i = 0; i < applications; i++)
        {
            await PowerCmd.Apply<VulnerablePower>(context, target, 1, applier, arrow);
            await PowerCmd.Apply<WeakPower>(context, target, 1, applier, arrow);
        }
    }
}
