using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MyStats.Data;

namespace MyStats.Patches;

/// <summary>
/// Resets picked cards tracker on run start.
/// </summary>
static class RunStartPatch
{
    public static void TryPatch(Harmony harmony)
    {
        var method = AccessTools.Method(typeof(RunManager), nameof(RunManager.GenerateRooms));
        if (method == null)
        {
            MainFile.Logger.Warn("Could not find RunManager.GenerateRooms.");
            return;
        }

        try
        {
            harmony.Patch(method, prefix: new HarmonyMethod(AccessTools.Method(typeof(RunStartPatch), nameof(Prefix))));
            MainFile.Logger.Info("Successfully patched RunManager.GenerateRooms.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch RunManager.GenerateRooms: {ex.Message}");
        }
    }

    static void Prefix()
    {
        StatsManager.ResetCurrentRun();
        MainFile.Logger.Info("New run started — reset picked cards tracker.");
    }
}

/// <summary>
/// Tracks run end (win/loss). Applied manually since the exact method name is unknown.
/// </summary>
static class RunOutcomePatch
{
    private static readonly MethodInfo? StateGetter = AccessTools.PropertyGetter(typeof(RunManager), "State");

    public static void TryPatchRunEnd(Harmony harmony)
    {
        string[] candidateNames = ["EndRun", "OnRunEnd", "FinishRun", "CompleteRun", "GameOver", "OnGameOver"];

        MethodInfo? targetMethod = null;
        foreach (var name in candidateNames)
        {
            targetMethod = AccessTools.Method(typeof(RunManager), name);
            if (targetMethod != null)
            {
                MainFile.Logger.Info($"Found run-end method: RunManager.{name}");
                break;
            }
        }

        if (targetMethod == null)
        {
            MainFile.Logger.Warn("Could not find run-end method by name. Run outcome tracking will be unavailable.");
            return;
        }

        try
        {
            harmony.Patch(targetMethod, postfix: new HarmonyMethod(AccessTools.Method(typeof(RunOutcomePatch), nameof(OnRunEnd))));
            MainFile.Logger.Info("Successfully patched run-end method.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch run-end method: {ex.Message}");
        }
    }

    static void OnRunEnd(RunManager __instance)
    {
        try
        {
            var isVictory = CheckVictory(__instance);
            if (isVictory)
            {
                StatsManager.RecordRunWin();
                MainFile.Logger.Info("Run ended with VICTORY.");
            }
            else
            {
                StatsManager.RecordRunLoss();
                MainFile.Logger.Info("Run ended with DEFEAT.");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in RunOutcomePatch.OnRunEnd: {ex.Message}");
        }
    }

    private static bool CheckVictory(RunManager instance)
    {
        if (StateGetter != null)
        {
            var state = StateGetter.Invoke(instance, []) as RunState;
            if (state != null)
            {
                var victoryProp = AccessTools.Property(typeof(RunState), "IsVictory")
                                  ?? AccessTools.Property(typeof(RunState), "Victory")
                                  ?? AccessTools.Property(typeof(RunState), "Won");
                if (victoryProp?.GetValue(state) is bool b) return b;

                var killedByProp = AccessTools.Property(typeof(RunState), "KilledBy")
                                   ?? AccessTools.Property(typeof(RunState), "KilledByEncounter");
                if (killedByProp != null) return killedByProp.GetValue(state) == null;
            }
        }

        MainFile.Logger.Warn("Could not determine run outcome, defaulting to loss.");
        return false;
    }
}
