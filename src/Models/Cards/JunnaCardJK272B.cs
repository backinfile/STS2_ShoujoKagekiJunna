using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK272B")]
public sealed class JunnaCardJK272B() : CatalogCard("JK272B", 1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    internal override bool IsPrintedKnowledge => true;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string AmountKey = "N0";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(AmountKey, 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var player = Owner;
        foreach (var enemy in player.Creature.CombatState!.HittableEnemies.Where(e => e.IsAlive).ToArray())
            await PowerCmd.Apply<VulnerablePower>(context, enemy, DynamicVars[AmountKey].IntValue, player.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
