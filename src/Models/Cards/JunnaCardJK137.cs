using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK137")]
[ShoujoKageki.Core.V1.ShineCard(6)]
public sealed class JunnaCardJK137() : CatalogCard("JK137", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;

    private const string DrawCountKey = "N0";
    private const string EnergyKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 2), new DynamicVar(EnergyKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var draw = (JunnaNotesDraw)ShoujoKageki.Core.V1.CardOptions.Create(ModelDb.GetById<JunnaNotesDraw>(ModelDb.GetId<JunnaNotesDraw>()), Owner);
        var energy = (JunnaNotesEnergy)ShoujoKageki.Core.V1.CardOptions.Create(ModelDb.GetById<JunnaNotesEnergy>(ModelDb.GetId<JunnaNotesEnergy>()), Owner);
        draw.DynamicVars["Amount"].BaseValue = DynamicVars[DrawCountKey].IntValue;
        energy.DynamicVars["Amount"].BaseValue = DynamicVars[EnergyKey].IntValue;
        var selected = await ShoujoKageki.Core.V1.CardOptions.Choose(context, [draw, energy], Owner);
        if (selected == draw) await CardPileCmd.Draw(context, DynamicVars[DrawCountKey].IntValue, Owner);
        else if (selected == energy) await PlayerCmd.GainEnergy(DynamicVars[EnergyKey].IntValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[DrawCountKey].UpgradeValueBy(1);
        DynamicVars[EnergyKey].UpgradeValueBy(1);
    }
}
