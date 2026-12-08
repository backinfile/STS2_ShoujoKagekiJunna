using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;

namespace ShoujoKagekiJunna.Models;

[CustomID("JUNNA_JA22_POWER")]
public sealed class JunnaPowerJA22() : CatalogPower("JA22")
{
    public override PowerStackType StackType => PowerStackType.Single;

    internal ArrowDestination Redirect(ArrowDeployment arrow)
    {
        if (arrow.Destination.Pile != PileType.Discard) return arrow.Destination;
        Flash();
        return new(arrow.Card.Owner, PileType.Hand, CardPilePosition.Bottom);
    }
}
