using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK32")]
public sealed class JunnaCardJK32() : CatalogCard("JK32", 3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    internal override bool IsPrintedKnowledge => true;

    private const string DrawCountKey = "N0";

    internal int DrawCount => DynamicVars[DrawCountKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(DrawCountKey, 1), new DynamicVar("N1", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJK32>(this, context, play);
        CardEffects.SetNamedFree(Owner, "JK32B", "JK32C");
    }

    protected override void OnUpgrade() => DynamicVars[DrawCountKey].UpgradeValueBy(1);
}
