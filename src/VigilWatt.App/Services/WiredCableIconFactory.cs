using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using ShapePath = Microsoft.UI.Xaml.Shapes.Path;

namespace VigilWatt.App.Services;

/// <summary>
/// 功 能： 有线徽标用的线缆插头线稿：列表、详情、小组件共用同一套画法。
/// 2026/12/24 01:45:00 SakuraManJi
/// 系统 USB 符文看起来像接口而不像线；这里按线缆构图自绘，不搬厂商素材。见 docs/dev/ui-style.md §3。
/// </summary>
public static class WiredCableIconFactory
{
    public const double BadgeWidth = 18;
    public const double BadgeHeight = 12;

    /// <summary>定尺线稿：名义框 24×14 再整体缩放，徽标里才跟 10 号字对齐。</summary>
    public static FrameworkElement Scaled(Color stroke, double width, double height) => new Viewbox
    {
        Width = width,
        Height = height,
        Stretch = Stretch.Uniform,
        Child = Glyph(stroke),
    };

    public static FrameworkElement Glyph(Color stroke)
    {
        var brush = new SolidColorBrush(stroke);
        var canvas = new Canvas { Width = 24, Height = 14 };

        canvas.Children.Add(new ShapePath
        {
            Stroke = brush,
            StrokeThickness = 1.55,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Data = Cable(),
        });

        var plug = new Rectangle
        {
            Width = 6.2,
            Height = 4.4,
            RadiusX = 1.15,
            RadiusY = 1.15,
            Stroke = brush,
            StrokeThickness = 1.45,
        };
        Canvas.SetLeft(plug, 16.9);
        Canvas.SetTop(plug, 0.85);
        canvas.Children.Add(plug);

        return canvas;
    }

    /// <summary>横段加圆角弯：连续正弦波在 12px 里会收成蝌蚪，分段线缆才像插头线。</summary>
    private static PathGeometry Cable()
    {
        var figure = new PathFigure
        {
            StartPoint = new Point(1.3, 12.1),
            IsClosed = false,
            IsFilled = false,
        };
        figure.Segments.Add(new LineSegment { Point = new Point(4.4, 12.1) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Point(6.3, 12.1),
            Point2 = new Point(6.3, 12.1),
            Point3 = new Point(6.3, 10.2),
        });
        figure.Segments.Add(new LineSegment { Point = new Point(6.3, 8.5) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Point(6.3, 6.6),
            Point2 = new Point(6.3, 6.6),
            Point3 = new Point(8.2, 6.6),
        });
        figure.Segments.Add(new LineSegment { Point = new Point(11.4, 6.6) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Point(13.3, 6.6),
            Point2 = new Point(13.3, 6.6),
            Point3 = new Point(13.3, 4.7),
        });
        figure.Segments.Add(new LineSegment { Point = new Point(13.3, 4.85) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Point(13.3, 3.05),
            Point2 = new Point(13.3, 3.05),
            Point3 = new Point(15.2, 3.05),
        });
        figure.Segments.Add(new LineSegment { Point = new Point(16.9, 3.05) });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
