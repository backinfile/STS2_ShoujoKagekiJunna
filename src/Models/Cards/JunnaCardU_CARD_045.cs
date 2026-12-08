using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_045")]
public sealed class JunnaCardU_CARD_045() : CatalogCard("U_CARD_045", 0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;

    private const string EnergyKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(2, ValueProp.Move), new DynamicVar(EnergyKey, 1)];

    private int _lastPlayTurn = -1;

    protected override bool ShouldGlowGoldInternal => EnergyTriggerTurn.HasValue;

    private int? EnergyTriggerTurn =>
        IsMutable && Owner?.PlayerCombatState is { } combat && _lastPlayTurn != combat.TurnNumber
            ? combat.TurnNumber
            : null;

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Card != this || !play.IsFirstInSeries || EnergyTriggerTurn is not { } turn)
            return Task.CompletedTask;

        _lastPlayTurn = turn;
        return PlayerCmd.GainEnergy(DynamicVars[EnergyKey].IntValue, Owner);
    }

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _lastPlayTurn = -1;
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}
