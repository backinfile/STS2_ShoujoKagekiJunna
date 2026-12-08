using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace ShoujoKagekiJunna.Models;

public abstract class CatalogPower(string designId) : CustomPowerModel
{
    public string DesignId => designId;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected virtual string IconId => DesignId;
    public override string CustomPackedIconPath => JunnaMod.ResourceRoot + $"images/powers/{IconId}.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
    public static bool Has(Player player, string id) => player.Creature.Powers.OfType<CatalogPower>().Any(p => p.DesignId == id);
}
