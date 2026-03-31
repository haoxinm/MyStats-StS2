using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MyStats.Data;
using MyStats.Patches;

namespace MyStats;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Godot.Node
{
    public const string ModId = "MyStats";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        StatsManager.Initialize();

        Harmony harmony = new(ModId);

        // All patches applied manually for safety — no PatchAll()
        CardRewardPatch.TryPatchCardRewards(harmony);
        ShopPatch.TryPatchShop(harmony);
        RunStartPatch.TryPatch(harmony);
        RunOutcomePatch.TryPatchRunEnd(harmony);
        CardUiPatch.TryPatch(harmony);

        Logger.Info("MyStats mod initialized.");
    }
}
