using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JH24")]
public sealed class JunnaCardJH24() : CatalogCard("JH24", 4, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;

    private const string CountKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(15, ValueProp.Move), new DynamicVar(CountKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        await Block(play); JunnaCombatHooks.AddMaxEnergy(player.PlayerCombatState!, DynamicVars[CountKey].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}
