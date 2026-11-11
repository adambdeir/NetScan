using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace NetScan.Controls;

/// <summary>
/// A white card with rounded corners, a thin border, and a soft shadow.
/// BackColor is the page color behind the card. FillColor is the card face.
/// Keep Padding at least as large as CornerRadius so child controls do not cover the corners.
/// </summary>
public sealed class CardPanel : Panel
{
    private const int ShadowDepth = 3;

    private Color fillColor = Color.White;
    private Color borderColor = Color.FromArgb(226, 232, 240);
    private int cornerRadius = 12;

    /// <summary>
    /// Creates a double-buffered card so resizing does not flicker.
    /// </summary>
    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    [Category("Appearance")]
    [DefaultValue(typeof(Color), "White")]
    public Color FillColor
    {
        get => fillColor;
        set
        {
            fillColor = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DefaultValue(typeof(Color), "226, 232, 240")]
    public Color BorderColor
    {
        get => borderColor;
        set
        {
            borderColor = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DefaultValue(12)]
    public int CornerRadius
    {
        get => cornerRadius;
        set
        {
            cornerRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>
    /// Sizes the card to its single child at the width the parent offers. The height is the child's
    /// height at that width, so wrapped content gets its real height. The width is the child's own
    /// width, capped at the offer, so a small card does not claim the whole line.
    /// </summary>
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (Controls.Count == 0)
        {
            return base.GetPreferredSize(proposedSize);
        }

        int width = proposedSize.Width > 0 && proposedSize.Width < int.MaxValue / 2 ? proposedSize.Width : Width;
        int innerWidth = Math.Max(1, width - Padding.Horizontal);
        Size inner = Controls[0].GetPreferredSize(new Size(innerWidth, 0));
        return new Size(Math.Min(width, inner.Width + Padding.Horizontal), inner.Height + Padding.Vertical);
    }

    /// <summary>
    /// Paints the page color, the shadow, the card face, and the border.
    /// </summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(BackColor);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var face = new Rectangle(0, 0, Width - 1, Height - 1 - ShadowDepth);
        if (face.Width <= 0 || face.Height <= 0)
        {
            return;
        }

        for (int layer = ShadowDepth; layer >= 1; layer--)
        {
            Rectangle shadow = face;
            shadow.Offset(0, layer);
            using GraphicsPath shadowPath = CreateRoundedPath(shadow, cornerRadius);
            using var shadowBrush = new SolidBrush(Color.FromArgb(10 + ((ShadowDepth - layer) * 4), 15, 23, 42));
            graphics.FillPath(shadowBrush, shadowPath);
        }

        using GraphicsPath facePath = CreateRoundedPath(face, cornerRadius);
        using var faceBrush = new SolidBrush(fillColor);
        using var borderPen = new Pen(borderColor, 1F);
        graphics.FillPath(faceBrush, facePath);
        graphics.DrawPath(borderPen, facePath);
    }

    /// <summary>
    /// Builds a rounded rectangle path. A radius of 0 gives square corners.
    /// </summary>
    private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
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
