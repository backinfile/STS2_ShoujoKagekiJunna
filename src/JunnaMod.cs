using System.Reflection;
using BaseLib.Patches.Content;
using BaseLib.Patches.Localization;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using ShoujoKagekiJunna.Combat;
using ShoujoKageki.Core.V1;

namespace ShoujoKagekiJunna;

[ModInitializer(nameof(Initialize))]
public static class JunnaMod
{
    public const string Id = "ShoujoKagekiJunna";
    public const string ResourceRoot = "res://ShoujoKagekiJunna/";
    public static MegaCrit.Sts2.Core.Logging.Logger Log { get; } = new(Id, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(Assembly.GetExecutingAssembly());
        CoreApi.Get<ICardPayloadRouting>().Register(HandArrow.Dispatch, _ => null);
        CoreApi.Get<ICardMovementPipeline>().Register(ArrowCombat.AfterMovement);
        Models.JunnaCardJA81B.RegisterDeployedUpgrade();
        MegaCrit.Sts2.Core.Combat.CombatManager.Instance.CombatEnded += _ => ArrowCombat.Clear();
        CardStateCopies.Initialize();
        CoreApi.Get<IPlayerStateEvents>().Restored += DynamicKnowledge.Normalize;
        KnowledgeCombat.Initialize();
        KnowledgeProgress.Initialize();
        Shine.RegisterDeferredResolutionPredicate(Models.CardCatalog.IsArrow);
        new Harmony(Id).PatchAll(Assembly.GetExecutingAssembly());
        ModHelper.SubscribeForCombatStateHooks(Id, _ => [ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>())]);
        DescriptionOverrides.CustomizeDescriptionPost += DynamicKnowledge.Describe;
        Log.Info("Junna 0.1.0 initialized.");
    }
}
