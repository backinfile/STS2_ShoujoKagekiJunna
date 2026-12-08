using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_208")]
public sealed class JunnaCardU_CARD_208() : CatalogCard("U_CARD_208", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    internal override CardType ArrowPayloadType => CardType.Attack;
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    private const string DebuffKey = "N1";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new DynamicVar(DebuffKey, 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        play = CardActions.ResolveTarget(play);
        await Attack(context, play);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<JunnaHuntingRevuePower>(context, target, DynamicVars[DebuffKey].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
