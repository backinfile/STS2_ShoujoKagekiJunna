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
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_U_CARD_348")]
public sealed class JunnaCardU_CARD_348() : CatalogCard("U_CARD_348", 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Draw);
        await CardActions.ChooseFreeUntilPlayed(context, this, PileType.Discard);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
