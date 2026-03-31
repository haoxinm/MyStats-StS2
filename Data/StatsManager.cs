using System.Text.Json;
using Godot;

namespace MyStats.Data;

public static class StatsManager
{
    private static CardStatsStore _store = new();
    private static readonly object Lock = new();
    private static string _modStatsPath = "";
    private static bool _savePending;
    private static readonly HashSet<string> CurrentRunPickedCards = new();

    private static readonly string ProgressSavePath = FindProgressSavePath();

    /// <summary>
    /// Dynamically locates the progress.save file by scanning Steam profile directories.
    /// Path structure: {AppData}/SlayTheSpire2/steam/{steamId}/modded/profile1/saves/progress.save
    /// </summary>
    private static string FindProgressSavePath()
    {
        var steamDir = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
            "SlayTheSpire2", "steam");

        if (Directory.Exists(steamDir))
        {
            foreach (var profileDir in Directory.GetDirectories(steamDir))
            {
                var candidate = Path.Combine(profileDir, "modded", "profile1", "saves", "progress.save");
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        // Fallback: return the expected path pattern (will fail gracefully in LoadFromProgressSave)
        return Path.Combine(steamDir, "unknown", "modded", "profile1", "saves", "progress.save");
    }

    public static void Initialize()
    {
        var userDataDir = OS.GetUserDataDir();
        var modDir = Path.Combine(userDataDir, "mystats");
        _modStatsPath = Path.Combine(modDir, "card_stats.json");

        if (File.Exists(_modStatsPath))
        {
            LoadFromModFile();
            MainFile.Logger.Info($"Loaded {_store.CardStats.Count} card stats from mod file.");
        }
        else
        {
            LoadFromProgressSave();
            MainFile.Logger.Info($"Bootstrapped {_store.CardStats.Count} card stats from progress.save.");
            SaveNow();
        }
    }

    private static void LoadFromModFile()
    {
        try
        {
            var json = File.ReadAllText(_modStatsPath);
            var raw = JsonSerializer.Deserialize<CardStatsStore>(json) ?? new CardStatsStore();

            // Normalize keys: strip "CARD." prefix so they match model.Id.Entry
            _store = new CardStatsStore { Version = raw.Version };
            foreach (var kvp in raw.CardStats)
            {
                _store.CardStats[NormalizeCardId(kvp.Key)] = kvp.Value;
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to load mod stats file: {ex.Message}");
            _store = new CardStatsStore();
        }
    }

    private static void LoadFromProgressSave()
    {
        try
        {
            if (!File.Exists(ProgressSavePath))
            {
                MainFile.Logger.Warn($"progress.save not found at: {ProgressSavePath}");
                return;
            }

            var json = File.ReadAllText(ProgressSavePath);
            var progressSave = JsonSerializer.Deserialize<ProgressSave>(json);
            if (progressSave?.CardStats == null) return;

            foreach (var entry in progressSave.CardStats)
            {
                var normalizedId = NormalizeCardId(entry.Id);
                _store.CardStats[normalizedId] = new CardStatsEntry
                {
                    TimesPicked = entry.TimesPicked,
                    TimesSkipped = entry.TimesSkipped,
                    TimesWon = entry.TimesWon,
                    TimesLost = entry.TimesLost
                };
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to load progress.save: {ex.Message}");
        }
    }

    public static CardStatsEntry? GetStats(string cardId)
    {
        lock (Lock)
        {
            return _store.CardStats.TryGetValue(cardId, out var entry) ? entry : null;
        }
    }

    public static void RecordOffered(string cardId)
    {
        // Offered = picked + skipped. We don't increment here;
        // we wait for the pick/skip decision.
    }

    public static void RecordPicked(string cardId)
    {
        lock (Lock)
        {
            var entry = GetOrCreate(cardId);
            entry.TimesPicked++;
            CurrentRunPickedCards.Add(cardId);
            ScheduleSave();
        }
    }

    public static void RecordSkipped(string cardId)
    {
        lock (Lock)
        {
            var entry = GetOrCreate(cardId);
            entry.TimesSkipped++;
            ScheduleSave();
        }
    }

    public static void RecordRunWin()
    {
        lock (Lock)
        {
            foreach (var cardId in CurrentRunPickedCards)
            {
                var entry = GetOrCreate(cardId);
                entry.TimesWon++;
            }
            CurrentRunPickedCards.Clear();
            ScheduleSave();
        }
    }

    public static void RecordRunLoss()
    {
        lock (Lock)
        {
            foreach (var cardId in CurrentRunPickedCards)
            {
                var entry = GetOrCreate(cardId);
                entry.TimesLost++;
            }
            CurrentRunPickedCards.Clear();
            ScheduleSave();
        }
    }

    public static void ResetCurrentRun()
    {
        lock (Lock)
        {
            CurrentRunPickedCards.Clear();
        }
    }

    /// <summary>
    /// Strips the "CARD." prefix so IDs match model.Id.Entry format.
    /// </summary>
    private static string NormalizeCardId(string cardId)
    {
        const string prefix = "CARD.";
        return cardId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? cardId.Substring(prefix.Length)
            : cardId;
    }

    private static CardStatsEntry GetOrCreate(string cardId)
    {
        if (!_store.CardStats.TryGetValue(cardId, out var entry))
        {
            entry = new CardStatsEntry();
            _store.CardStats[cardId] = entry;
        }
        return entry;
    }

    private static void ScheduleSave()
    {
        if (_savePending) return;
        _savePending = true;

        Task.Run(async () =>
        {
            await Task.Delay(500);
            SaveNow();
            _savePending = false;
        });
    }

    private static void SaveNow()
    {
        try
        {
            var dir = Path.GetDirectoryName(_modStatsPath)!;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json;
            lock (Lock)
            {
                json = JsonSerializer.Serialize(_store, new JsonSerializerOptions { WriteIndented = true });
            }
            File.WriteAllText(_modStatsPath, json);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to save stats: {ex.Message}");
        }
    }
}
