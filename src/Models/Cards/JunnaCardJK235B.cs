using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK235B")]
public sealed class JunnaCardJK235B() : CatalogCard("JK235B", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override bool GainsBlock => true;

    private const string DrawCountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move), new DynamicVar(DrawCountKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await Block(play);
        await CardActions.DrawMatching(context, player, CardCatalog.IsKnowledge, DynamicVars[DrawCountKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
