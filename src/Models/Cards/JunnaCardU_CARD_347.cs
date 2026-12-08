using System.Runtime.CompilerServices;
using BaseLib.Utils.Attributes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_347")]
public sealed class JunnaCardU_CARD_347() : CatalogCard("U_CARD_347", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        var arrows = ArrowCombat.WaitingFor(Owner).Select(arrow => arrow.Card)
            .Where(card => card.IsUpgradable).ToArray();
        if (arrows.Length == 0) return;
        if (IsUpgraded)
            CardCmd.Upgrade(arrows, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.HorizontalLayout);
        else
            CardCmd.Upgrade(Owner.RunState.Rng.CombatCardSelection.NextItem(arrows)!);
    }
}
