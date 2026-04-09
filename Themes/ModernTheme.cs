using System.Drawing;

namespace MultiBrowser.Themes;

/// <summary>
/// Modern 2026 Design System - Luxurious Dark Theme
/// </summary>
public static class ModernTheme
{
    // ==================== COLORS ====================
    
    // Backgrounds
    public static readonly Color BackgroundDark = ColorFromHex("#0F1419");
    public static readonly Color Surface = ColorFromHex("#1A1F2E");
    public static readonly Color SurfaceElevated = ColorFromHex("#252B3B");
    public static readonly Color SurfaceHover = ColorFromHex("#2D3548");
    
    // Primary (Indigo)
    public static readonly Color Primary = ColorFromHex("#6366F1");
    public static readonly Color PrimaryHover = ColorFromHex("#4F46E5");
    public static readonly Color PrimaryLight = ColorFromHex("#818CF8");
    
    // Accent & Status
    public static readonly Color Accent = ColorFromHex("#F59E0B"); // Gold
    public static readonly Color Success = ColorFromHex("#10B981");
    public static readonly Color Warning = ColorFromHex("#F59E0B");
    public static readonly Color Error = ColorFromHex("#EF4444");
    
    // Text
    public static readonly Color TextPrimary = ColorFromHex("#F9FAFB");
    public static readonly Color TextSecondary = ColorFromHex("#9CA3AF");
    public static readonly Color TextMuted = ColorFromHex("#6B7280");
    
    // Borders
    public static readonly Color Border = ColorFromHex("#374151");
    public static readonly Color BorderLight = ColorFromHex("#4B5563");
    
    // ==================== GRADIENTS ====================
    
    public static readonly Color[] PrimaryGradient = new[]
    {
        ColorFromHex("#6366F1"),
        ColorFromHex("#8B5CF6")
    };
    
    public static readonly Color[] AccentGradient = new[]
    {
        ColorFromHex("#F59E0B"),
        ColorFromHex("#F97316")
    };
    
    // ==================== TYPOGRAPHY ====================
    
    public static readonly Font HeaderLarge = new("Segoe UI", 24F, FontStyle.Bold);
    public static readonly Font HeaderMedium = new("Segoe UI", 18F, FontStyle.Bold);
    public static readonly Font HeaderSmall = new("Segoe UI", 16F, FontStyle.Bold);
    
    public static readonly Font BodyLarge = new("Segoe UI", 14F, FontStyle.Regular);
    public static readonly Font BodyRegular = new("Segoe UI", 13F, FontStyle.Regular);
    public static readonly Font BodySmall = new("Segoe UI", 12F, FontStyle.Regular);
    
    public static readonly Font Caption = new("Segoe UI", 11F, FontStyle.Regular);
    
    // ==================== SPACING ====================
    
    public const int SpacingXS = 4;
    public const int SpacingS = 8;
    public const int SpacingM = 16;
    public const int SpacingL = 24;
    public const int SpacingXL = 32;
    public const int SpacingXXL = 48;
    
    // ==================== BORDER RADIUS ====================
    
    public const int RadiusS = 6;
    public const int RadiusM = 8;
    public const int RadiusL = 12;
    public const int RadiusXL = 16;
    public const int RadiusFull = 999; // Pill shape
    
    // ==================== SHADOWS ====================
    
    public const int ShadowBlurS = 8;
    public const int ShadowBlurM = 16;
    public const int ShadowBlurL = 24;
    
    public static readonly Color ShadowColor = Color.FromArgb(40, 0, 0, 0);
    public static readonly Color ShadowColorStrong = Color.FromArgb(80, 0, 0, 0);
    
    // ==================== ANIMATION ====================
    
    public const int AnimationFast = 150;
    public const int AnimationNormal = 250;
    public const int AnimationSlow = 400;
    
    // ==================== HELPER METHODS ====================
    
    private static Color ColorFromHex(string hex)
    {
        hex = hex.Replace("#", "");
        
        int r = Convert.ToInt32(hex.Substring(0, 2), 16);
        int g = Convert.ToInt32(hex.Substring(2, 2), 16);
        int b = Convert.ToInt32(hex.Substring(4, 2), 16);
        
        return Color.FromArgb(255, r, g, b);
    }
    
    public static Color WithOpacity(Color color, int alpha)
    {
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }
    
    public static Brush CreateGradientBrush(Rectangle bounds, Color[] colors, float angle = 45f)
    {
        if (colors.Length < 2) return new SolidBrush(colors[0]);
        
        return new System.Drawing.Drawing2D.LinearGradientBrush(
            bounds,
            colors[0],
            colors[1],
            angle
        );
    }
}
