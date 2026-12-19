namespace Cadence.App.Tokens;

/// <summary>
/// Cadence color tokens — dark theme matching macOS Cadence.
/// Matches macOS CadenceUI/Tokens/CadenceColor.swift.
/// </summary>
public static class CadenceColor
{
    // Backgrounds
    public static readonly string Background = "#1C1C1E";
    public static readonly string Surface = "#2C2C2E";
    public static readonly string SurfaceElevated = "#3A3A3C";
    public static readonly string Border = "#3A3A3C";

    // Text
    public static readonly string TextPrimary = "#FFFFFF";
    public static readonly string TextSecondary = "#8E8E93";
    public static readonly string TextTertiary = "#636366";

    // Accent
    public static readonly string Accent = "#0A84FF";
    public static readonly string AccentSecondary = "#32D74B";
    public static readonly string AccentWarning = "#FF9F0A";
    public static readonly string AccentDanger = "#FF453A";

    // Semantic
    public static readonly string Success = "#32D74B";
    public static readonly string Warning = "#FF9F0A";
    public static readonly string Error = "#FF453A";
}

/// <summary>
/// Typography tokens.
/// Matches macOS CadenceUI/Tokens/CadenceType.swift.
/// </summary>
public static class CadenceType
{
    public static readonly string Title1 = "Segoe UI, 28";
    public static readonly string Title2 = "Segoe UI, 22";
    public static readonly string Title3 = "Segoe UI, 20";
    public static readonly string Headline = "Segoe UI, 17";
    public static readonly string Body = "Segoe UI, 15";
    public static readonly string Callout = "Segoe UI, 15";
    public static readonly string Subhead = "Segoe UI, 15";
    public static readonly string Footnote = "Segoe UI, 13";
    public static readonly string Caption1 = "Segoe UI, 12";
    public static readonly string Caption2 = "Segoe UI, 11";
}

/// <summary>
/// Mono font tokens for tickets, times, hashes.
/// Matches macOS CadenceUI: Geist Mono bundled for tickets/times/hashes.
/// </summary>
public static class CadenceMono
{
    public static readonly string Family = "Geist Mono";
    public static readonly string Small = "Geist Mono, 11";
    public static readonly string Regular = "Geist Mono, 13";
}

/// <summary>
/// Spacing tokens on a 4-point grid.
/// Matches macOS CadenceUI/Tokens/CadenceSpace.swift.
/// </summary>
public static class CadenceSpace
{
    public static readonly int Xxxs = 2;
    public static readonly int Xxs = 4;
    public static readonly int Xs = 6;
    public static readonly int Sm = 8;
    public static readonly int Md = 12;
    public static readonly int Lg = 16;
    public static readonly int Xl = 20;
    public static readonly int Xxl = 24;
    public static readonly int Xxxl = 32;
}

/// <summary>
/// Motion/easing tokens.
/// Matches macOS CadenceUI/Tokens/CadenceMotion.swift.
/// </summary>
public static class CadenceMotion
{
    public static readonly string Fast = "0.15";
    public static readonly string Normal = "0.30";
    public static readonly string Slow = "0.45";
}

/// <summary>
/// Mark tokens for the day circle.
/// Matches macOS CadenceUI/Tokens/CadenceMarkTokens.swift.
/// </summary>
public static class CadenceMarkTokens
{
    public static readonly int CircleSize = 28;
    public static readonly int CircleSmall = 20;
}

/// <summary>
/// Symbol tokens (SF Symbols equivalent on Windows — Segoe Fluent Icons).
/// Matches macOS CadenceUI/Tokens/CadenceSymbols.swift.
/// </summary>
public static class CadenceSymbols
{
    public static readonly string Today = "\uE8A9";        // Calendar
    public static readonly string Log = "\uE8B5";          // List
    public static readonly string Insights = "\uE8A6";     // Chart
    public static readonly string Proof = "\uE8B8";        // Document
    public static readonly string Settings = "\uE8B3";     // Gear
    public static readonly string Inbox = "\uE8CA";        // Inbox
    public static readonly string Recap = "\uE8B6";        // Book
    public static readonly string Seal = "\uE8D3";         // Lock
    public static readonly string Plus = "\uE80B";         // Add
    public static readonly string Check = "\uE80A";        // Accept
    public static readonly string Chevron = "\uE814";      // ChevronRight
}

/// <summary>
/// Token sheet — aggregates all design tokens.
/// Matches macOS CadenceUI/Tokens/TokenSheet.swift.
/// </summary>
public static class TokenSheet
{
    public static void Apply(System.Windows.Application app)
    {
        // Tokens are defined in App.xaml; this is a hook for programmatic application.
    }
}
