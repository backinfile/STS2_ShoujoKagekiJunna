using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK127")]
public sealed class JunnaCardJK127() : CatalogCard("JK127", 1, CardType.Power, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("N0", 1)];

    internal override bool CanBeGeneratedAsKnowledgeMember => false;

    CharacterModel ITomeCard.TomeCharacter => ModelDb.Character<Junna>();

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardGrantPower.Install<JunnaPowerJK127>(this, context, play);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
