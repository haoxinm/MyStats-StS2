using System.Text.Json.Serialization;

namespace MyStats.Data;

public class CardStatsEntry
{
    [JsonPropertyName("times_picked")]
    public int TimesPicked { get; set; }

    [JsonPropertyName("times_skipped")]
    public int TimesSkipped { get; set; }

    [JsonPropertyName("times_won")]
    public int TimesWon { get; set; }

    [JsonPropertyName("times_lost")]
    public int TimesLost { get; set; }

    [JsonIgnore]
    public int TimesOffered => TimesPicked + TimesSkipped;

    [JsonIgnore]
    public float PickRate => TimesOffered > 0 ? (float)TimesPicked / TimesOffered : 0f;

    [JsonIgnore]
    public float WinRate => (TimesWon + TimesLost) > 0 ? (float)TimesWon / (TimesWon + TimesLost) : 0f;
}

public class CardStatsStore
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("card_stats")]
    public Dictionary<string, CardStatsEntry> CardStats { get; set; } = new();
}

/// <summary>
/// Matches the structure of the game's progress.save card_stats array entries.
/// </summary>
internal class ProgressSaveCardEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("times_picked")]
    public int TimesPicked { get; set; }

    [JsonPropertyName("times_skipped")]
    public int TimesSkipped { get; set; }

    [JsonPropertyName("times_won")]
    public int TimesWon { get; set; }

    [JsonPropertyName("times_lost")]
    public int TimesLost { get; set; }
}

internal class ProgressSave
{
    [JsonPropertyName("card_stats")]
    public List<ProgressSaveCardEntry> CardStats { get; set; } = new();
}
