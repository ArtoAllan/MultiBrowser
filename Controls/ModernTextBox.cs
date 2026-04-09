using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MultiBrowser.Themes;

namespace MultiBrowser.Controls;

/// <summary>
/// Modern TextBox with border styling and optional icons
/// </summary>
public class ModernTextBox : TextBox
{
    private bool _isFocused = false;
    private Panel _container;
    private Label _placeholderLabel;
    
    public string PlaceholderText { get; set; } = "";
    public bool UseBorderStyle { get; set; } = true;
    
    public ModernTextBox()
    {
        // Set defaults
        BorderStyle = BorderStyle.None;
        BackColor = ModernTheme.SurfaceElevated;
        ForeColor = ModernTheme.TextPrimary;
        Font = ModernTheme.BodyRegular;
        Padding = new Padding(ModernTheme.SpacingS);
        
        // Create container panel for custom border
        _container = new Panel
        {
            BackColor = ModernTheme.SurfaceElevated,
            Padding = new Padding(1)
        };
        
        // Setup placeholder
        _placeholderLabel = new Label
        {
            Text = PlaceholderText,
            ForeColor = ModernTheme.TextMuted,
            Font = ModernTheme.BodyRegular,
            BackColor = Color.Transparent,
            AutoSize = false,
            Cursor = Cursors.IBeam
        };
        _placeholderLabel.Click += (s, e) => Focus();
        
        UpdatePlaceholder();
    }
    
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        UpdatePlaceholder();
    }
    
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _isFocused = true;
        Invalidate();
        Parent?.Invalidate(); // Redraw border
    }
    
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _isFocused = false;
        Invalidate();
        Parent?.Invalidate(); // Redraw border
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        if (UseBorderStyle)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            // Draw bottom border
            var borderColor = _isFocused ? ModernTheme.Primary : ModernTheme.Border;
            var borderWidth = _isFocused ? 2f : 1f;
            
            using (var pen = new Pen(borderColor, borderWidth))
            {
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
        }
    }
    
    private void UpdatePlaceholder()
    {
        _placeholderLabel.Visible = string.IsNullOrEmpty(Text);
    }
    
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_placeholderLabel != null)
        {
            _placeholderLabel.Location = new Point(4, (Height - _placeholderLabel.Height) / 2);
            _placeholderLabel.Size = new Size(Width - 8, Height);
        }
    }
    
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent != null && !string.IsNullOrEmpty(PlaceholderText))
        {
            Parent.Controls.Add(_placeholderLabel);
            _placeholderLabel.Location = new Point(Left + 4, Top + (Height - _placeholderLabel.Height) / 2);
            _placeholderLabel.BringToFront();
        }
    }
}
