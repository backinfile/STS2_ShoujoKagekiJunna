using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_206_POWER")]
public sealed class JunnaPowerU_CARD_206() : CardGrantPower("U_CARD_206")
{
    protected override int StackAmount() => Amount;
    protected override IEnumerable<string> DescribeGrants() =>
        [Format(("CardsLeft", CardsLeft), ("Amount", Amount))];

    private static int Threshold => ModelDb.Card<JunnaCardU_CARD_206>().DynamicVars[JunnaCardU_CARD_206.ThresholdKey].IntValue;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        base.CanonicalVars.Append(new DynamicVar("CardsLeft", Threshold));

    internal int CardsLeft => DynamicVars["CardsLeft"].IntValue;

    protected override int AmountPerGrant(Grant grant) => grant.V(JunnaCardU_CARD_206.EnergyKey);

    protected override async Task AfterPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!CardCatalog.IsKnowledge(play.Card)) return;
        if (_grants.Count == 1 && ReferenceEquals(play, _grants[0].InstalledBy)) return;

        var cardsLeft = DynamicVars["CardsLeft"];
        bool triggered = --cardsLeft.BaseValue == 0;
        if (triggered) cardsLeft.BaseValue = Threshold;
        Synchronize();

        if (!triggered) return;
        Flash();
        await PlayerCmd.GainEnergy(Amount, Owner.Player!);
    }
}
