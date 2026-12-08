using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK32C")]
public sealed class JunnaCardJK32C() : CatalogCard("JK32C", 2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move), new DynamicVar("N1", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await Block(play); CardEffects.SetNamedFree(player, "JK32", "JK32B");
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}
