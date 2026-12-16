using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopPet.Services;

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public static readonly Color Background = Color.FromArgb(255, 43, 43, 51);
    public static readonly Color Text = Color.FromArgb(255, 242, 242, 245);

    private static readonly Color Hover = Color.FromArgb(255, 60, 60, 72);
    private static readonly Color Pressed = Color.FromArgb(255, 73, 74, 90);
    private static readonly Color Border = Color.FromArgb(255, 68, 68, 82);
    private static readonly Color Separator = Color.FromArgb(255, 66, 66, 78);
    private static readonly Color DisabledText = Color.FromArgb(255, 138, 138, 148);
    private static readonly Color DangerText = Color.FromArgb(255, 255, 138, 138);
    private static readonly Color Accent = Color.FromArgb(255, 96, 165, 250);
    private static readonly Color Arrow = Color.FromArgb(255, 196, 196, 208);

    public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        if (d <= 0 || bounds.Width <= d || bounds.Height <= d)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Background);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        var g = e.Graphics;
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using var path = RoundedRect(bounds, 10);
        using var pen = new Pen(Border, 1f);
        g.DrawPath(pen, path);
        g.SmoothingMode = oldMode;
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Background);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !e.Item.Pressed)
        {
            return;
        }

        var g = e.Graphics;
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(3, 1, Math.Max(0, e.Item.Width - 6), Math.Max(0, e.Item.Height - 2));
        using var path = RoundedRect(rect, 6);
        using var brush = new SolidBrush(e.Item.Pressed ? Pressed : Hover);
        g.FillPath(brush, path);
        g.SmoothingMode = oldMode;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (!e.Item.Enabled)
        {
            e.TextColor = DisabledText;
        }
        else if (Equals(e.Item.Tag, "danger"))
        {
            e.TextColor = DangerText;
        }
        else
        {
            e.TextColor = Text;
        }

        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        if (e.Vertical)
        {
            var x = e.Item.Bounds.Left + e.Item.Width / 2;
            using var vpen = new Pen(Separator, 1f);
            e.Graphics.DrawLine(vpen, x, e.Item.Bounds.Top + 6, x, e.Item.Bounds.Bottom - 6);
            return;
        }

        var y = e.Item.Bounds.Top + e.Item.Height / 2;
        using var pen = new Pen(Separator, 1f);
        e.Graphics.DrawLine(pen, e.Item.Bounds.Left + 12, y, e.Item.Bounds.Right - 12, y);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics;
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var area = e.ImageRectangle;
        if (area.Width <= 0 || area.Height <= 0)
        {
            area = new Rectangle(4, e.Item.Bounds.Top, 22, e.Item.Bounds.Height);
        }

        var cx = area.Left + area.Width / 2f;
        var cy = area.Top + area.Height / 2f;

        using var pen = new Pen(Accent, 2.1f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(pen, new[]
        {
            new PointF(cx - 5.5f, cy),
            new PointF(cx - 1.6f, cy + 4f),
            new PointF(cx + 6f, cy - 4.5f),
        });

        g.SmoothingMode = oldMode;
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        var g = e.Graphics;
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var r = e.ArrowRectangle;
        if (r.Width <= 0 || r.Height <= 0)
        {
            if (e.Item == null)
            {
                return;
            }

            r = new Rectangle(e.Item.Bounds.Right - 20, e.Item.Bounds.Top, 16, e.Item.Bounds.Height);
        }

        var cx = r.Left + r.Width / 2f;
        var cy = r.Top + r.Height / 2f;

        using var pen = new Pen(Arrow, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(pen, new[]
        {
            new PointF(cx - 2.5f, cy - 4f),
            new PointF(cx + 2f, cy),
            new PointF(cx - 2.5f, cy + 4f),
        });

        g.SmoothingMode = oldMode;
    }
}
