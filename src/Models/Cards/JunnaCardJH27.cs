using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JH27")]
public sealed class JunnaCardJH27() : CatalogCard("JH27", 3, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(18, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(6);
}
