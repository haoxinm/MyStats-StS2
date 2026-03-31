using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MyStats.Data;
using MyStats.UI;

namespace MyStats.Patches;

/// <summary>
/// Patches NCard.Reload to overlay pick rate and win rate labels on cards
/// when they appear in reward or shop contexts.
/// </summary>
static class CardUiPatch
{
    private const string OverlayNodeName = "MyStatsOverlay";

    public static void TryPatch(Harmony harmony)
    {
        var method = AccessTools.Method(typeof(NCard), "Reload");
        if (method == null)
        {
            MainFile.Logger.Warn("Could not find NCard.Reload. Stats overlay will be unavailable.");
            return;
        }

        try
        {
            harmony.Patch(method, postfix: new HarmonyMethod(AccessTools.Method(typeof(CardUiPatch), nameof(Postfix))));
            MainFile.Logger.Info("Successfully patched NCard.Reload.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch NCard.Reload: {ex.Message}");
        }
    }

    static void Postfix(NCard __instance)
    {
        try
        {
            // Clean up existing overlay
            foreach (var child in __instance.GetChildren())
            {
                if (child.Name.ToString().StartsWith(OverlayNodeName))
                {
                    child.QueueFree();
                }
            }

            var model = __instance.Model;
            if (model == null) return;

            // Defer overlay creation to the next frame so the node tree
            // is fully set up (handles save/load where parents aren't ready yet).
            var instance = __instance;
            Callable.From(() => AddOverlay(instance)).CallDeferred();
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in CardUiPatch.Postfix: {ex.Message}");
        }
    }

    private static void AddOverlay(NCard card)
    {
        try
        {
            if (!GodotObject.IsInstanceValid(card)) return;

            // Clean up any overlay that might have been queued
            foreach (var child in card.GetChildren())
            {
                if (child.Name.ToString().StartsWith(OverlayNodeName))
                {
                    child.QueueFree();
                }
            }

            var model = card.Model;
            if (model == null) return;

            // Only show in reward/shop contexts
            if (!IsInRewardOrShopContext(card)) return;

            var cardId = model.Id.Entry;
            var stats = StatsManager.GetStats(cardId) ?? new CardStatsEntry();

            var overlay = new StatsOverlayControl();
            overlay.Name = OverlayNodeName;
            card.AddChild(overlay);
            overlay.Setup(stats);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in CardUiPatch.AddOverlay: {ex.Message}");
        }
    }

    private static bool IsInRewardOrShopContext(Node node)
    {
        var current = node.GetParent();
        int depth = 0;
        const int maxDepth = 15;

        while (current != null && depth < maxDepth)
        {
            var typeName = current.GetType().Name;
            var nodeName = current.Name.ToString();

            // Reward screen — NCardRewardSelectionScreen or CardReward
            if (typeName.Contains("CardReward") || nodeName.Contains("CardReward"))
                return true;

            // Grid selection screens (deck upgrade, transform, enchant from events)
            // but NOT NChooseACardSelectionScreen which is in-combat card selection
            if (typeName.Contains("CardGridSelection") || nodeName.Contains("CardGridSelection"))
                return true;

            // Reward selection screen specifically (not the generic "CardSelection" substring)
            if (typeName.Contains("CardRewardSelection") || typeName.Contains("RewardsScreen"))
                return true;

            // Shop / Merchant
            if (typeName.Contains("Merchant") || typeName.Contains("Shop") ||
                nodeName.Contains("Merchant") || nodeName.Contains("Shop"))
                return true;

            current = current.GetParent();
            depth++;
        }

        return false;
    }
}
