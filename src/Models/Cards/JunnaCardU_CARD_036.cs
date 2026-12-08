using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_036")]
public sealed class JunnaCardU_CARD_036() : CatalogCard("U_CARD_036", 3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string VulnerableKey = "N0";
    private const string WeakKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(VulnerableKey, 9), new DynamicVar(WeakKey, 9)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        var player = Owner;
        if (play.Target is { IsAlive: true } debuffTarget)
        {
            await PowerCmd.Apply<VulnerablePower>(context, debuffTarget, DynamicVars[VulnerableKey].IntValue, player.Creature, this);
            await PowerCmd.Apply<WeakPower>(context, debuffTarget, DynamicVars[WeakKey].IntValue, player.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
