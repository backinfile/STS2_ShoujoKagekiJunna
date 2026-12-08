using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_210")]
[ShoujoKageki.Core.V1.ShineCard(9)]
public sealed class JunnaCardU_CARD_210() : CatalogCard("U_CARD_210", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("InBattle", CombatManager.Instance.IsInProgress);
    }

    internal Task RemoveDefend()
    {
        var defenses = Owner.Deck.Cards.OfType<JunnaDefend>().ToArray();
        return defenses.Length == 0 ? Task.CompletedTask
            : CardPileCmd.RemoveFromDeck(Owner.RunState.Rng.Niche.NextItem(defenses)!);
    }

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
