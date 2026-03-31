using Godot;
using MyStats.Data;

namespace MyStats.UI;

/// <summary>
/// A Godot Control that displays pick rate (bottom-right, white)
/// and win rate (top-right, green) on a card.
/// </summary>
internal partial class StatsOverlayControl : Control
{
    private static readonly Color WhiteColor = new(1f, 1f, 1f);
    private static readonly Color GreenColor = new(0.2f, 0.9f, 0.2f);
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.8f);

    private const int FontSize = 18;
    private const int ShadowOffsetX = 1;
    private const int ShadowOffsetY = 1;
    private const float Margin = 8f;
    private const float LabelWidth = 100f;
    private const float LabelHeight = 24f;

    public void Setup(CardStatsEntry stats)
    {
        MouseFilter = MouseFilterEnum.Ignore;

        // NCard's origin is at the card's center. The Frame child at (-150, -211)
        // with Size (300, 422) defines the actual card rect.
        var (cardPos, cardSize) = FindCardRect();
        Position = cardPos;
        Size = cardSize;

        // Win rate label — top right corner
        var winLabel = CreateLabel($"Win: {stats.WinRate:P0}", GreenColor);
        AddChild(winLabel);
        winLabel.Size = new Vector2(LabelWidth, LabelHeight);
        winLabel.Position = new Vector2(cardSize.X - LabelWidth - Margin, Margin);

        // Pick rate label — bottom right corner
        var pickLabel = CreateLabel($"Pick: {stats.PickRate:P0}", WhiteColor);
        AddChild(pickLabel);
        pickLabel.Size = new Vector2(LabelWidth, LabelHeight);
        pickLabel.Position = new Vector2(cardSize.X - LabelWidth - Margin, cardSize.Y - LabelHeight - Margin);
    }

    private (Vector2 position, Vector2 size) FindCardRect()
    {
        var fallbackPos = new Vector2(-150, -211);
        var fallbackSize = new Vector2(300, 422);

        var ncard = GetParent<Control>();
        if (ncard == null) return (fallbackPos, fallbackSize);

        var container = ncard.GetNodeOrNull<Control>("CardContainer");
        if (container == null) return (fallbackPos, fallbackSize);

        var frame = container.GetNodeOrNull<Control>("Frame");
        if (frame != null && frame.Size.X > 0)
            return (frame.Position, frame.Size);

        var shadow = container.GetNodeOrNull<Control>("Shadow");
        if (shadow != null && shadow.Size.X > 0)
            return (shadow.Position, shadow.Size);

        return (fallbackPos, fallbackSize);
    }

    private static Label CreateLabel(string text, Color color)
    {
        var label = new Label
        {
            Text = text,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", FontSize);
        label.AddThemeColorOverride("font_shadow_color", ShadowColor);
        label.AddThemeConstantOverride("shadow_offset_x", ShadowOffsetX);
        label.AddThemeConstantOverride("shadow_offset_y", ShadowOffsetY);

        return label;
    }
}
