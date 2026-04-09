using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MultiBrowser.Themes;

namespace MultiBrowser.Controls;

/// <summary>
/// Modern Card container with rounded corners, shadows, and hover effects
/// </summary>
public class ModernCard : Panel
{
    private bool _isHovered = false;
    private float _hoverProgress = 0f;
    private System.Windows.Forms.Timer _animationTimer;
    
    public bool Interactive { get; set; } = false;
    public bool ShowShadow { get; set; } = true;
    
    public ModernCard()
    {
        // Set defaults
        BackColor = ModernTheme.Surface;
        Padding = new Padding(ModernTheme.SpacingL);
        
        // Setup animation
        _animationTimer = new System.Windows.Forms.Timer();
        _animationTimer.Interval = 16; // ~60fps
        _animationTimer.Tick += AnimationTimer_Tick;
        
        // Enable double buffering
        SetStyle(ControlStyles.UserPaint | 
                 ControlStyles.AllPaintingInWmPaint | 
                 ControlStyles.OptimizedDoubleBuffer | 
                 ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
    }
    
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Interactive)
        {
            _isHovered = true;
            Cursor = Cursors.Hand;
            _animationTimer.Start();
        }
    }
    
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (Interactive)
        {
            _isHovered = false;
            Cursor = Cursors.Default;
            _animationTimer.Start();
        }
    }
    
    private void AnimationTimer_Tick(object sender, EventArgs e)
    {
        if (_isHovered && _hoverProgress < 1f)
        {
            _hoverProgress += 0.15f;
            if (_hoverProgress >= 1f)
            {
                _hoverProgress = 1f;
                _animationTimer.Stop();
            }
            Invalidate();
        }
        else if (!_isHovered && _hoverProgress > 0f)
        {
            _hoverProgress -= 0.15f;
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
        
        // Calculate elevation
        int liftOffset = (int)(_hoverProgress * 3);
        var cardRect = new Rectangle(0, -liftOffset, Width, Height);
        
        // Draw shadow
        if (ShowShadow)
        {
            int shadowSize = (int)(6 + _hoverProgress * 4);
            var shadowRect = new Rectangle(
                shadowSize / 2, 
                shadowSize / 2 + liftOffset, 
                Width - shadowSize, 
                Height - shadowSize);
            
            using (var shadowPath = GetRoundedRectangle(shadowRect, ModernTheme.RadiusL))
            {
                using (var shadowBrush = new SolidBrush(
                    Color.FromArgb((int)(30 + _hoverProgress * 20), 0, 0, 0)))
                {
                    g.FillPath(shadowBrush, shadowPath);
                }
            }
        }
        
        // Draw card background
        using (var cardPath = GetRoundedRectangle(cardRect, ModernTheme.RadiusL))
        {
            // Background color (slightly lighter on hover)
            var bgColor = Interactive && _hoverProgress > 0
                ? ModernTheme.SurfaceHover
                : BackColor;
            
            using (var bgBrush = new SolidBrush(bgColor))
            {
                g.FillPath(bgBrush, cardPath);
            }
            
            // Border
            using (var borderPen = new Pen(ModernTheme.Border, 1f))
            {
                g.DrawPath(borderPen, cardPath);
            }
        }
    }
    
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Don't paint background - we handle it in OnPaint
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
        
        // Top left
        path.AddArc(arc, 180, 90);
        
        // Top right
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        
        // Bottom right
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        
        // Bottom left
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
