using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JK27_POWER")]
public sealed class JunnaPowerJK27() : CatalogPower("JK27")
{
    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
        => play.Card.Owner == Owner.Player && play.IsFirstInSeries && CardCatalog.IsKnowledge(play.Card)
            ? KnowledgeCombat.DrawPartners(context, play.Card) : Task.CompletedTask;
}
