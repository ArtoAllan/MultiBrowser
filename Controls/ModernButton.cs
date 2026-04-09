using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MultiBrowser.Themes;

namespace MultiBrowser.Controls;

/// <summary>
/// Modern Button with gradients, rounded corners, and smooth hover effects
/// </summary>
public class ModernButton : Button
{
    private bool _isHovered = false;
    private System.Windows.Forms.Timer _animationTimer;
    private float _hoverProgress = 0f;
    
    public enum ButtonStyle
    {
        Primary,      // Gradient indigo
        Secondary,    // Surface with border
        Success,      // Green
        Danger,       // Red
        Ghost         // Transparent with border
    }
    
    public ButtonStyle Style { get; set; } = ButtonStyle.Primary;
    public bool UseGradient { get; set; } = true;
    
    public ModernButton()
    {
        // Remove default button styling
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Color.Transparent;
        FlatAppearance.MouseDownBackColor = Color.Transparent;
        
        // Set defaults
        Font = ModernTheme.BodyRegular;
        ForeColor = ModernTheme.TextPrimary;
        Cursor = Cursors.Hand;
        Padding = new Padding(ModernTheme.SpacingM, ModernTheme.SpacingS, 
                              ModernTheme.SpacingM, ModernTheme.SpacingS);
        
        // Setup animation
        _animationTimer = new System.Windows.Forms.Timer();
        _animationTimer.Interval = 16; // ~60fps
        _animationTimer.Tick += AnimationTimer_Tick;
        
        // Enable double buffering and transparency
        SetStyle(ControlStyles.UserPaint | 
                 ControlStyles.AllPaintingInWmPaint | 
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.SupportsTransparentBackColor, true);
        
        BackColor = Color.Transparent;
    }
    
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        _animationTimer.Start();
    }
    
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _animationTimer.Start();
    }
    
    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        if (_isHovered && _hoverProgress < 1f)
        {
            _hoverProgress += 0.1f;
            if (_hoverProgress >= 1f)
            {
                _hoverProgress = 1f;
                _animationTimer.Stop();
            }
            Invalidate();
        }
        else if (!_isHovered && _hoverProgress > 0f)
        {
            _hoverProgress -= 0.1f;
            if (_hoverProgress <= 0f)
            {
                _hoverProgress = 0f;
                _animationTimer.Stop();
            }
            Invalidate();
        }
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        
        // Calculate hover effect
        int liftOffset = (int)(_hoverProgress * 2);
        var drawRect = new Rectangle(0, -liftOffset, Width, Height);
        var path = GetRoundedRectangle(drawRect, ModernTheme.RadiusM);
        
        // Draw shadow (stronger on hover)
        if (_hoverProgress > 0)
        {
            using (var shadowPath = GetRoundedRectangle(
                new Rectangle(2, 2 + liftOffset, Width - 4, Height - 4), 
                ModernTheme.RadiusM))
            {
                using (var shadowBrush = new SolidBrush(
                    Color.FromArgb((int)(60 * _hoverProgress), 0, 0, 0)))
                {
                    g.FillPath(shadowBrush, shadowPath);
                }
            }
        }
        
        // Draw background
        using (Brush bgBrush = GetBackgroundBrush(drawRect))
        {
            g.FillPath(bgBrush, path);
        }
        
        // Draw border for certain styles
        if (Style == ButtonStyle.Secondary || Style == ButtonStyle.Ghost)
        {
            using (var pen = new Pen(ModernTheme.Border, 1.5f))
            {
                g.DrawPath(pen, path);
            }
        }
        
        // Draw text
        var textRect = new Rectangle(0, 0, Width, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
    
    private Brush GetBackgroundBrush(Rectangle bounds)
    {
        Color baseColor, hoverColor;
        
        switch (Style)
        {
            case ButtonStyle.Primary:
                if (UseGradient)
                    return ModernTheme.CreateGradientBrush(bounds, ModernTheme.PrimaryGradient);
                baseColor = ModernTheme.Primary;
                hoverColor = ModernTheme.PrimaryHover;
                break;
                
            case ButtonStyle.Secondary:
                baseColor = ModernTheme.Surface;
                hoverColor = ModernTheme.SurfaceHover;
                break;
                
            case ButtonStyle.Success:
                baseColor = ModernTheme.Success;
                hoverColor = ModernTheme.Success;
                break;
                
            case ButtonStyle.Danger:
                baseColor = ModernTheme.Error;
                hoverColor = ModernTheme.Error;
                break;
                
            case ButtonStyle.Ghost:
                baseColor = Color.Transparent;
                hoverColor = ModernTheme.Surface;
                break;
                
            default:
                baseColor = ModernTheme.Primary;
                hoverColor = ModernTheme.PrimaryHover;
                break;
        }
        
        // Interpolate between base and hover
        int r = (int)(baseColor.R + (hoverColor.R - baseColor.R) * _hoverProgress);
        int g = (int)(baseColor.G + (hoverColor.G - baseColor.G) * _hoverProgress);
        int b = (int)(baseColor.B + (hoverColor.B - baseColor.B) * _hoverProgress);
        
        return new SolidBrush(Color.FromArgb(255, r, g, b));
    }
    
    private GraphicsPath GetRoundedRectangle(Rectangle bounds, int radius)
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
        
        // Top left arc
        path.AddArc(arc, 180, 90);
        
        // Top right arc
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        
        // Bottom right arc
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        
        // Bottom left arc
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        
        path.CloseFigure();
        return path;
    }
    
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animationTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
