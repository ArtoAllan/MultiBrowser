using System.Drawing;
using System.Drawing.Drawing2D;

namespace MultiBrowser.Themes;

public static class ModernUI
{
    // Backgrounds
    public static readonly Color White = Color.FromArgb(255, 255, 255);
    public static readonly Color BgLight = Color.FromArgb(249, 250, 251);
    public static readonly Color SidebarBg = Color.FromArgb(255, 255, 255);
    public static readonly Color HeaderBg = Color.FromArgb(255, 255, 255);
    
    // Accents
    public static readonly Color Primary = Color.FromArgb(59, 130, 246); // Blue
    public static readonly Color PrimaryHover = Color.FromArgb(37, 99, 235);
    public static readonly Color Success = Color.FromArgb(34, 197, 94); // Green
    public static readonly Color Warning = Color.FromArgb(245, 158, 11); // Amber
    public static readonly Color Error = Color.FromArgb(239, 68, 68); // Red
    
    // Text
    public static readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
    
    // Borders
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color RowHover = Color.FromArgb(248, 250, 252);
    
    // Fonts
    public static readonly Font HeaderLarge = new Font("Segoe UI Semibold", 18);
    public static readonly Font HeaderMedium = new Font("Segoe UI Semibold", 14);
    public static readonly Font HeaderSmall = new Font("Segoe UI Semibold", 10);
    public static readonly Font BodyBold = new Font("Segoe UI Semibold", 9);
    public static readonly Font BodyRegular = new Font("Segoe UI", 9);
    public static readonly Font BodySmall = new Font("Segoe UI", 8);

    public static void PaintRoundedRect(Graphics g, Rectangle bounds, int radius, Color color, int borderSize = 0, Color borderColor = default)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = GetRoundedPath(bounds, radius))
        {
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
            if (borderSize > 0)
            {
                using (var pen = new Pen(borderColor == default ? Border : borderColor, borderSize))
                {
                    g.DrawPath(pen, path);
                }
            }
        }
    }

    public static GraphicsPath GetRoundedPath(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        Size size = new Size(diameter, diameter);
        Rectangle arc = new Rectangle(bounds.Location, size);
        GraphicsPath path = new GraphicsPath();

        if (radius == 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}
