using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK11")]
public sealed class JunnaCardJK11() : CatalogCard("JK11", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardActions.Recall(context, this, "JK11B");
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
