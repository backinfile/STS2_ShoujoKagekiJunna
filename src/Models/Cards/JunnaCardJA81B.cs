using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA81B")]
public sealed class JunnaCardJA81B() : JunnaArrowCard("JA81B", 0, CardRarity.Token, TargetType.AnyEnemy)
{
    private const int UpgradeTurnReduction = 1;

    internal static void RegisterDeployedUpgrade()
        => CoreApi.Get<ICardUpgrades>().Register(
            card => card is JunnaCardJA81B && card.Pile?.Type == ArrowPile.PileId,
            (card, _, _) => ArrowCombat.Find(card) is { Resolving: false } meteor
                ? ArrowCombat.Accelerate(new BlockingPlayerChoiceContext(), meteor, UpgradeTurnReduction)
                : Task.CompletedTask);

    internal override CardType ArrowPayloadType => CardType.Attack;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(0, ValueProp.Move), new DynamicVar("Turns", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(-UpgradeTurnReduction);
}
