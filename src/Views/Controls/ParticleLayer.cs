using System.Windows;
using System.Windows.Media;
using DesktopPet.Services;

namespace DesktopPet.Views.Controls;

/// <summary>矢量绘制 ParticleSystem 中的粒子，不参与命中测试，仅在粒子活动期间重绘。</summary>
public sealed class ParticleLayer : FrameworkElement
{
    private static readonly Geometry HeartGeometry = CreateHeart();
    private static readonly Geometry SparkleGeometry = CreateSparkle();
    private static readonly Geometry DropletGeometry = CreateDroplet();
    private static readonly Geometry NoteGeometry = CreateNote();

    private static readonly Brush[][] Palettes =
    [
        CreateBrushes(0xFF7A9E, 0xFF5C8A, 0xFF9DB4),  // Heart
        CreateBrushes(0xFFD86B, 0xFFE9A8, 0xFFF6D6),  // Sparkle
        CreateBrushes(0x5BB8FF, 0x7FCBFF, 0xA8DCFF),  // Droplet
        CreateBrushes(0xB48CFF, 0xC9AEFF, 0x9D7BFF),  // Note
    ];

    private ParticleSystem? _system;
    private ParticleAssetService? _assets;

    public ParticleLayer()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = false;
        Focusable = false;
    }

    public void Attach(ParticleSystem system)
    {
        _system = system;
    }

    public void AttachAssets(ParticleAssetService assets)
    {
        _assets = assets;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var system = _system;
        if (system == null || system.Particles.Count == 0)
        {
            return;
        }

        foreach (var p in system.Particles)
        {
            var t = 1.0 - p.Life / p.MaxLife;
            var age = p.MaxLife - p.Life;
            if (t < 0 || t > 1)
            {
                continue;
            }

            var alpha = Math.Min(1.0, age / 0.07) * Math.Min(1.0, p.Life / (p.MaxLife * 0.5));
            var popIn = 0.45 + 0.55 * EaseOutBack(Math.Min(1.0, age / 0.12));
            var scale = (p.Size / 12.0) * popIn;
            if (p.Kind == ParticleKind.Sparkle)
            {
                // 星星轻微闪烁
                scale *= 0.86 + 0.14 * Math.Sin(age * 30.0 + p.SwayPhase);
            }

            alpha = Math.Clamp(alpha, 0.0, 1.0);
            if (alpha <= 0.001 || scale <= 0.001)
            {
                continue;
            }

            var matrix = Matrix.Identity;
            matrix.Scale(scale, scale);
            if (Math.Abs(p.Rot) > 0.001)
            {
                matrix.Rotate(p.Rot * 180.0 / Math.PI);
            }

            matrix.Translate(p.X, p.Y);

            dc.PushOpacity(alpha);
            dc.PushTransform(new MatrixTransform(matrix));
            var customImage = _assets?.GetImage(p.Kind);
            if (customImage != null)
            {
                // 自定义图片（已归一化为正方形透明底），按与矢量图形相近的视觉尺寸绘制
                dc.DrawImage(customImage, new Rect(-14, -14, 28, 28));
            }
            else
            {
                dc.DrawGeometry(GetBrush(p.Kind, p.Variant), null, GetGeometry(p.Kind));
            }

            dc.Pop();
            dc.Pop();
        }
    }

    private static Geometry GetGeometry(ParticleKind kind) => kind switch
    {
        ParticleKind.Heart => HeartGeometry,
        ParticleKind.Sparkle => SparkleGeometry,
        ParticleKind.Droplet => DropletGeometry,
        ParticleKind.Note => NoteGeometry,
        _ => SparkleGeometry,
    };

    private static Brush GetBrush(ParticleKind kind, byte variant)
    {
        var palette = Palettes[(int)kind];
        return palette[variant % palette.Length];
    }

    private static Brush[] CreateBrushes(params uint[] colors)
    {
        var brushes = new Brush[colors.Length];
        for (var i = 0; i < colors.Length; i++)
        {
            var c = colors[i];
            var brush = new SolidColorBrush(Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c));
            brush.Freeze();
            brushes[i] = brush;
        }

        return brushes;
    }

    private static Geometry CreateHeart()
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0, 8.5), true, true);
            ctx.BezierTo(new Point(-2, 4), new Point(-10, 1), new Point(-10, -4), true, true);
            ctx.BezierTo(new Point(-10, -9.5), new Point(-4.5, -11), new Point(-1.6, -8.6), true, true);
            ctx.BezierTo(new Point(-0.8, -7.9), new Point(-0.3, -6.8), new Point(0, -5.4), true, true);
            ctx.BezierTo(new Point(0.3, -6.8), new Point(0.8, -7.9), new Point(1.6, -8.6), true, true);
            ctx.BezierTo(new Point(4.5, -11), new Point(10, -9.5), new Point(10, -4), true, true);
            ctx.BezierTo(new Point(10, 1), new Point(2, 4), new Point(0, 8.5), true, true);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateSparkle()
    {
        const double outer = 12.0;
        const double inner = 2.8;
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0, -outer), true, true);
            ctx.PolyLineTo(
                [
                    new Point(inner, -inner),
                    new Point(outer, 0),
                    new Point(inner, inner),
                    new Point(0, outer),
                    new Point(-inner, inner),
                    new Point(-outer, 0),
                    new Point(-inner, -inner),
                ],
                true,
                true);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateDroplet()
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0, -12), true, true);
            ctx.BezierTo(new Point(3.5, -5.5), new Point(8, -1.5), new Point(8, 3.5), true, true);
            ctx.ArcTo(new Point(-8, 3.5), new Size(8, 8), 0, false, SweepDirection.Clockwise, true, true);
            ctx.BezierTo(new Point(-8, -1.5), new Point(-3.5, -5.5), new Point(0, -12), true, true);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateNote()
    {
        var head = new EllipseGeometry(new Point(-3.2, 7.2), 6.2, 4.6)
        {
            Transform = new RotateTransform(-22, -3.2, 7.2),
        };
        var stem = new RectangleGeometry(new Rect(1.8, -11.5, 2.8, 18.4));

        var flag = new StreamGeometry();
        using (var ctx = flag.Open())
        {
            ctx.BeginFigure(new Point(4.6, -11.5), true, true);
            ctx.LineTo(new Point(11.5, -7.0), true, true);
            ctx.LineTo(new Point(11.5, -3.0), true, true);
            ctx.LineTo(new Point(4.6, -7.5), true, true);
        }

        flag.Freeze();

        var group = new GeometryGroup
        {
            FillRule = FillRule.Nonzero,
        };
        group.Children.Add(head);
        group.Children.Add(stem);
        group.Children.Add(flag);
        group.Freeze();
        return group;
    }

    private static double EaseOutBack(double t)
    {
        const double c1 = 1.70158;
        const double c3 = c1 + 1.0;
        var x = t - 1.0;
        return 1.0 + c3 * x * x * x + c1 * x * x;
    }
}
