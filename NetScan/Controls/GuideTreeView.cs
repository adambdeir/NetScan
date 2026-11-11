using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace NetScan.Controls;

/// <summary>
/// The Help contents list. Each row is drawn as a full-width item with a chevron for sections
/// that have topics: pointing right when closed and down when open. No dotted lines, no plus boxes.
/// One click on a section opens or closes it, so a double click does not toggle it twice.
/// </summary>
public sealed class GuideTreeView : TreeView
{
    private const int WmLButtonDblClk = 0x0203;
    private const int WmLButtonDown = 0x0201;
    private const int TvmSetExtendedStyle = 0x112C;
    private const int TvsExDoubleBuffer = 0x0004;
    private const int ChevronSize = 10;
    private const int LevelIndent = 18;

    private static readonly Color AccentColor = Color.FromArgb(37, 99, 235);
    private static readonly Color SelectedFill = Color.FromArgb(219, 234, 254);
    private static readonly Color HoverFill = Color.FromArgb(241, 245, 249);
    private static readonly Color SectionText = Color.FromArgb(15, 23, 42);
    private static readonly Color TopicText = Color.FromArgb(71, 85, 105);
    private static readonly Color SelectedText = Color.FromArgb(30, 64, 175);
    private static readonly Color ChevronColor = Color.FromArgb(100, 116, 139);

    private readonly Font sectionFont = new("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
    private readonly Font topicFont = new("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

    /// <summary>
    /// Sets the drawing mode and the flat look. These are fixed properties of this control.
    /// </summary>
    public GuideTreeView()
    {
        DrawMode = TreeViewDrawMode.OwnerDrawAll;
        FullRowSelect = true;
        HotTracking = true;
        ShowLines = false;
        ShowPlusMinus = false;
        ShowRootLines = false;
        HideSelection = false;
        BorderStyle = BorderStyle.None;
        ItemHeight = 34;
        Indent = LevelIndent;
    }

    /// <summary>
    /// Turns on the native tree's double buffering so hover and selection repaint without flicker.
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SendMessage(Handle, TvmSetExtendedStyle, (IntPtr)TvsExDoubleBuffer, (IntPtr)TvsExDoubleBuffer);
    }

    /// <summary>
    /// Treats the second click of a double click as a normal click.
    /// The native tree would otherwise expand or collapse the section an extra time.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmLButtonDblClk)
        {
            m.Msg = WmLButtonDown;
        }

        base.WndProc(ref m);
    }

    /// <summary>
    /// Opens or closes a section when its row is clicked.
    /// </summary>
    protected override void OnNodeMouseClick(TreeNodeMouseClickEventArgs e)
    {
        base.OnNodeMouseClick(e);
        if (e.Button != MouseButtons.Left || e.Node == null || e.Node.Nodes.Count == 0)
        {
            return;
        }

        if (e.Node.IsExpanded)
        {
            e.Node.Collapse();
        }
        else
        {
            e.Node.Expand();
        }
    }

    /// <summary>
    /// Draws one row: highlight, accent bar, chevron, and text.
    /// </summary>
    protected override void OnDrawNode(DrawTreeNodeEventArgs e)
    {
        if (e.Node == null || e.Bounds.Width <= 0 || e.Bounds.Height <= 0)
        {
            return;
        }

        Graphics graphics = e.Graphics;
        var row = new Rectangle(0, e.Bounds.Y, ClientSize.Width, e.Bounds.Height);
        using (var background = new SolidBrush(BackColor))
        {
            graphics.FillRectangle(background, row);
        }

        bool selected = ReferenceEquals(e.Node, SelectedNode);
        bool hot = (e.State & TreeNodeStates.Hot) == TreeNodeStates.Hot;
        var pill = new Rectangle(row.X + 2, row.Y + 2, row.Width - 4, row.Height - 4);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        if (selected || hot)
        {
            using GraphicsPath path = CreateRoundedPath(pill, 8);
            using var fill = new SolidBrush(selected ? SelectedFill : HoverFill);
            graphics.FillPath(fill, path);
        }

        if (selected)
        {
            using var accent = new SolidBrush(AccentColor);
            graphics.FillRectangle(accent, pill.X, pill.Y + 7, 3, pill.Height - 14);
        }

        int x = 12 + (e.Node.Level * LevelIndent);
        int centerY = row.Y + (row.Height / 2);

        if (e.Node.Nodes.Count > 0)
        {
            DrawChevron(graphics, x, centerY, e.Node.IsExpanded, selected ? AccentColor : ChevronColor);
        }

        int textX = x + ChevronSize + 10;
        var textBounds = new Rectangle(textX, row.Y, Math.Max(0, row.Right - textX - 8), row.Height);
        Font font = e.Node.Level == 0 ? sectionFont : topicFont;
        Color color = selected ? SelectedText : e.Node.Level == 0 ? SectionText : TopicText;
        TextRenderer.DrawText(
            graphics,
            e.Node.Text,
            font,
            textBounds,
            color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    /// <summary>
    /// Releases the row fonts.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            sectionFont.Dispose();
            topicFont.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Draws a right-pointing chevron for a closed section, or a down-pointing one for an open section.
    /// </summary>
    private static void DrawChevron(Graphics graphics, int x, int centerY, bool expanded, Color color)
    {
        using var pen = new Pen(color, 2F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        PointF[] points = expanded
            ? new[]
            {
                new PointF(x + 1, centerY - 2),
                new PointF(x + 5, centerY + 2),
                new PointF(x + 9, centerY - 2)
            }
            : new[]
            {
                new PointF(x + 3, centerY - 4),
                new PointF(x + 7, centerY),
                new PointF(x + 3, centerY + 4)
            };

        graphics.DrawLines(pen, points);
    }

    /// <summary>
    /// Builds the rounded highlight behind a row.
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

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
