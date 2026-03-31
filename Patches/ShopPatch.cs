using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MyStats.Data;

namespace MyStats.Patches;

/// <summary>
/// Tracks card purchases from the shop.
/// All patches are applied manually since the exact method signatures are uncertain.
/// </summary>
static class ShopPatch
{
    public static void TryPatchShop(Harmony harmony)
    {
        TryPatchShopPurchase(harmony);
    }

    private static void TryPatchShopPurchase(Harmony harmony)
    {
        // MerchantEntry.OnTryPurchase is abstract — we need to find concrete implementations
        // Try patching MerchantCardEntry.OnTryPurchase instead
        var targetMethod = AccessTools.Method(typeof(MerchantCardEntry), "OnTryPurchase");

        if (targetMethod == null)
        {
            // Try other candidate method names
            string[] candidates = ["OnTryPurchase", "Purchase", "OnPurchase", "TryPurchase", "Buy"];
            foreach (var name in candidates)
            {
                targetMethod = AccessTools.Method(typeof(MerchantCardEntry), name);
                if (targetMethod != null)
                {
                    MainFile.Logger.Info($"Found shop purchase method: MerchantCardEntry.{name}");
                    break;
                }
            }
        }

        if (targetMethod == null)
        {
            MainFile.Logger.Warn("Could not find shop purchase method. Shop tracking will be unavailable.");
            return;
        }

        try
        {
            var postfix = new HarmonyMethod(AccessTools.Method(typeof(ShopPatch), nameof(OnCardPurchased)));
            harmony.Patch(targetMethod, postfix: postfix);
            MainFile.Logger.Info("Successfully patched shop purchase method.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch shop purchase: {ex.Message}");
        }
    }

    static void OnCardPurchased(MerchantCardEntry __instance)
    {
        try
        {
            var cardModel = ShopHelper.GetCardModelFromEntry(__instance);
            if (cardModel == null) return;

            var cardId = cardModel.Id.Entry;
            StatsManager.RecordPicked(cardId);
            MainFile.Logger.Info($"Card purchased from shop: {cardId}");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in ShopPatch.OnCardPurchased: {ex.Message}");
        }
    }
}

static class ShopHelper
{
    public static CardModel? GetCardModelFromEntry(MerchantCardEntry entry)
    {
        try
        {
            // Try properties first
            var prop = AccessTools.Property(typeof(MerchantCardEntry), "Card")
                       ?? AccessTools.Property(typeof(MerchantCardEntry), "Model")
                       ?? AccessTools.Property(typeof(MerchantCardEntry), "CardModel");

            if (prop != null)
                return prop.GetValue(entry) as CardModel;

            // Try fields
            var field = AccessTools.Field(typeof(MerchantCardEntry), "_card")
                        ?? AccessTools.Field(typeof(MerchantCardEntry), "_model")
                        ?? AccessTools.Field(typeof(MerchantCardEntry), "Card");

            if (field != null)
                return field.GetValue(entry) as CardModel;

            // Try base class fields
            var baseField = AccessTools.Field(typeof(MerchantEntry), "_model")
                            ?? AccessTools.Field(typeof(MerchantEntry), "Model");
            if (baseField != null)
            {
                var val = baseField.GetValue(entry);
                if (val is CardModel cm) return cm;
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error accessing card model from merchant entry: {ex.Message}");
        }

        return null;
    }
}
