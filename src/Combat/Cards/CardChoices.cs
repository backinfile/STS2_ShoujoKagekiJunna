using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.Combat;

public static class CardChoices
{
    public static LocString Prompt(CardModel source, int count = 1)
    {
        string modelId = source is JunnaCard junna ? CardCatalog.Get(junna.DesignId).ModelId : source.Id.Entry;
        var prompt = new LocString("cards", modelId + ".selectionScreenPrompt");
        source.DynamicVars.AddTo(prompt);
        prompt.Add("Cards", count);
        return prompt;
    }

    public static async Task AccelerateTargets(PlayerChoiceContext context, CatalogCard source, int turns)
    {
        var own = (JunnaArrowTargetSelf)ShoujoKageki.Core.V1.CardOptions.Create(ModelDb.GetById<JunnaArrowTargetSelf>(ModelDb.GetId<JunnaArrowTargetSelf>()), source.Owner);
        var enemies = (JunnaArrowTargetEnemy)ShoujoKageki.Core.V1.CardOptions.Create(ModelDb.GetById<JunnaArrowTargetEnemy>(ModelDb.GetId<JunnaArrowTargetEnemy>()), source.Owner);
        own.DynamicVars["Turns"].BaseValue = turns;
        enemies.DynamicVars["Turns"].BaseValue = turns;
        var selected = await ShoujoKageki.Core.V1.CardOptions.Choose(context, [own, enemies], source.Owner);
        if (selected is JunnaArrowTargetChoice choice)
            await ArrowCombat.ApplyAcceleration(context, source.Owner, choice.Acceleration, snapshotTargets: true);
    }
}
