using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

internal sealed partial class AuditScenario
{
    private async Task CheckReadingLinks()
    {
        var original = player.Deck.Cards.ToHashSet();
        var reading = CardCatalog.Model("JK122B");
        string[] expected = ["JK274", "JK275", "JK314"];
        var expectedGroup = expected.Prepend("JK122B").Order().ToArray();

        try
        {
            var preview = (CatalogCard)reading.MutableClone();
            preview.Owner = player;
            var displayed = DynamicKnowledge.Members(preview).Select(CardCatalog.DesignId).Order();
            Check("读书的预览列出三张关联", displayed.SequenceEqual(expectedGroup), true);

            await ObtainFromTome(reading.Id);
            var gained = player.Deck.Cards.Where(card => !original.Contains(card)).ToArray();
            Check("永久获得读书时每张关联各发一张", gained.Select(CardCatalog.DesignId).Order()
                .SequenceEqual(expectedGroup), true);
            await CardPileCmd.RemoveFromDeck(gained, showPreview: false);

            foreach (var (id, count) in new[] { ("JK275", 2), ("JK274", 1), ("JK314", 3) })
            {
                await ObtainFromTome(CardCatalog.Model(id).Id);
                var rewards = player.Deck.Cards.Where(card => !original.Contains(card)).ToArray();
                Check(id + " 仍发放规定数量的读书", rewards.Count(card => card.Id == reading.Id), count);
                Check(id + " 不经读书重复发放其他关联", rewards.Length, count + 1);
                await CardPileCmd.RemoveFromDeck(rewards, showPreview: false);
            }
        }
        finally
        {
            await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Where(card => !original.Contains(card)).ToArray(), showPreview: false);
        }

        async Task ObtainFromTome(ModelId id)
        {
            var tome = (DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
            tome.AncientCard = id;
            await RelicCmd.Obtain(tome, player);
            await RelicCmd.Remove(tome);
        }
    }
}
