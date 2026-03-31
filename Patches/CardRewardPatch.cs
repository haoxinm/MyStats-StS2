using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MyStats.Data;

namespace MyStats.Patches;

/// <summary>
/// Tracks card offers and picks from the card reward screen.
/// All patches applied manually for safety.
/// </summary>
static class CardRewardPatch
{
    public static void TryPatchCardRewards(Harmony harmony)
    {
        TryPatchOnSelect(harmony);
        TryPatchOnSkipped(harmony);
    }

    private static void TryPatchOnSelect(Harmony harmony)
    {
        var method = AccessTools.Method(typeof(CardReward), "OnSelect");
        if (method == null)
        {
            MainFile.Logger.Warn("Could not find CardReward.OnSelect. Card pick tracking will be unavailable.");
            return;
        }

        try
        {
            harmony.Patch(method, postfix: new HarmonyMethod(AccessTools.Method(typeof(CardRewardPatch), nameof(OnCardSelected))));
            MainFile.Logger.Info("Successfully patched CardReward.OnSelect.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch CardReward.OnSelect: {ex.Message}");
        }
    }

    private static void TryPatchOnSkipped(Harmony harmony)
    {
        var method = AccessTools.Method(typeof(CardReward), "OnSkipped");
        if (method == null)
        {
            MainFile.Logger.Warn("Could not find CardReward.OnSkipped. Card skip tracking will be unavailable.");
            return;
        }

        try
        {
            harmony.Patch(method, postfix: new HarmonyMethod(AccessTools.Method(typeof(CardRewardPatch), nameof(OnCardSkipped))));
            MainFile.Logger.Info("Successfully patched CardReward.OnSkipped.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to patch CardReward.OnSkipped: {ex.Message}");
        }
    }

    static void OnCardSelected(CardReward __instance)
    {
        try
        {
            var selectedCard = CardRewardHelper.GetSelectedCard(__instance);
            if (selectedCard == null) return;

            var selectedId = selectedCard.Id.Entry;
            StatsManager.RecordPicked(selectedId);

            var choices = CardRewardHelper.GetChoices(__instance);
            if (choices != null)
            {
                foreach (var card in choices)
                {
                    if (card == null) continue;
                    var cardId = card.Id.Entry;
                    if (cardId != selectedId)
                    {
                        StatsManager.RecordSkipped(cardId);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in CardRewardPatch.OnCardSelected: {ex.Message}");
        }
    }

    static void OnCardSkipped(CardReward __instance)
    {
        try
        {
            var choices = CardRewardHelper.GetChoices(__instance);
            if (choices != null)
            {
                foreach (var card in choices)
                {
                    if (card == null) continue;
                    StatsManager.RecordSkipped(card.Id.Entry);
                }
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error in CardRewardPatch.OnCardSkipped: {ex.Message}");
        }
    }
}

static class CardRewardHelper
{
    public static IReadOnlyList<CardModel>? GetChoices(CardReward reward)
    {
        try
        {
            var field = AccessTools.Field(typeof(CardReward), "_cards")
                        ?? AccessTools.Field(typeof(CardReward), "_choices")
                        ?? AccessTools.Field(typeof(CardReward), "Cards");

            if (field != null)
                return field.GetValue(reward) as IReadOnlyList<CardModel>;

            var prop = AccessTools.Property(typeof(CardReward), "Cards")
                       ?? AccessTools.Property(typeof(CardReward), "Choices");

            if (prop != null)
                return prop.GetValue(reward) as IReadOnlyList<CardModel>;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error accessing card choices: {ex.Message}");
        }

        return null;
    }

    public static CardModel? GetSelectedCard(CardReward reward)
    {
        try
        {
            var prop = AccessTools.Property(typeof(CardReward), "Model")
                       ?? AccessTools.Property(typeof(CardReward), "SelectedCard")
                       ?? AccessTools.Property(typeof(CardReward), "Card");

            if (prop != null)
                return prop.GetValue(reward) as CardModel;

            var field = AccessTools.Field(typeof(CardReward), "_model")
                        ?? AccessTools.Field(typeof(CardReward), "_selectedCard")
                        ?? AccessTools.Field(typeof(CardReward), "_card");

            if (field != null)
                return field.GetValue(reward) as CardModel;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Error accessing selected card: {ex.Message}");
        }

        return null;
    }
}
