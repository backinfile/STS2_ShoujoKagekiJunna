using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_PRECIOUS_MEMORIES_POWER")]
public sealed class JunnaPreciousMemoriesPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/U_CARD_008.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players)
            await KnowledgeProgress.GrantFriends(player, Amount);
    }
}

[CustomID("JUNNA_SHARE_TOGETHER_POWER")]
public sealed class JunnaShareTogetherPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + "images/powers/JK260.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Owner.Creature != Owner || !play.IsLastInSeries ||
            play.Resources.EnergyValue < JunnaCardU_CARD_229.RequiredEnergyValue) return;

        Flash();
        foreach (var player in Owner.CombatState!.Players.Where(player => player.Creature.IsAlive))
            await CardPileCmd.Draw(context, Amount, player);
    }
}
