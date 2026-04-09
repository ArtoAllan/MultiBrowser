using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MultiBrowser.Themes;

namespace MultiBrowser.Controls;

/// <summary>
/// Status badge with color-coded pill shape
/// </summary>
public class StatusBadge : Label
{
    public enum Status
    {
        Running,
        Stopped,
        Error,
        Warning,
        Info
    }
    
    private Status _status = Status.Info;
    
    public Status BadgeStatus
    {
        get => _status;
        set
        {
            _status = value;
            UpdateAppearance();
        }
    }
    
    public StatusBadge()
    {
        // Enable double buffering
        SetStyle(ControlStyles.UserPaint | 
                 ControlStyles.AllPaintingInWmPaint | 
                 ControlStyles.OptimizedDoubleBuffer | 
                 ControlStyles.ResizeRedraw, true);
        
        Font = ModernTheme.BodySmall;
        AutoSize = false;
        TextAlign = ContentAlignment.MiddleCenter;
        Padding = new Padding(ModernTheme.SpacingM, ModernTheme.SpacingXS, 
                             ModernTheme.SpacingM, ModernTheme.SpacingXS);
        
        UpdateAppearance();
    }
    
    private void UpdateAppearance()
    {
        switch (_status)
        {
            case Status.Running:
                BackColor = ModernTheme.Success;
                ForeColor = Color.White;
                Text = "● Running";
                break;
                
            case Status.Stopped:
                BackColor = ModernTheme.TextMuted;
                ForeColor = Color.White;
                Text = "○ Stopped";
                break;
                
            case Status.Error:
                BackColor = ModernTheme.Error;
                ForeColor = Color.White;
                Text = "✕ Error";
                break;
                
            case Status.Warning:
                BackColor = ModernTheme.Warning;
                ForeColor = ModernTheme.BackgroundDark;
                Text = "⚠ Warning";
                break;
                
            case Status.Info:
                BackColor = ModernTheme.Primary;
                ForeColor = Color.White;
                Text = "ⓘ Info";
                break;
        }
        
        // Calculate size based on text
        using (var g = CreateGraphics())
        {
            var textSize = g.MeasureString(Text, Font);
            Width = (int)textSize.Width + ModernTheme.SpacingM * 2;
            Height = (int)textSize.Height + ModernTheme.SpacingXS * 2;
        }
        
        Invalidate();
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        
        // Draw pill-shaped background
        using (var bgBrush = new SolidBrush(BackColor))
        using (var path = GetRoundedRectangle(ClientRectangle, Height / 2))
        {
            g.FillPath(bgBrush, path);
        }
        
        // Draw text
        using (var textBrush = new SolidBrush(ForeColor))
        {
            var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(Text, Font, textBrush, ClientRectangle, format);
        }
    }
    
    private GraphicsPath GetRoundedRectangle(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        Size size = new Size(diameter, diameter);
        Rectangle arc = new Rectangle(bounds.Location, size);
        GraphicsPath path = new GraphicsPath();
        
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
    
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Don't paint background - we handle it in OnPaint
    }
}
