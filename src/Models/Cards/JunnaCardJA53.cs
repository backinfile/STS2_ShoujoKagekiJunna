using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA53")]
public sealed class JunnaCardJA53() : CatalogCard("JA53", 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override bool GainsBlock => true;

    private const string CardsKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move), new DynamicVar(CardsKey, 1), new DynamicVar("N2", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await Block(play);
        await CardActions.DrawMatching(context, player, c => CardActions.HasNumericCost(c) && CardActions.Cost(c) == 0, DynamicVars[CardsKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}
