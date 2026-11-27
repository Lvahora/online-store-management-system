using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using OnlineStore.Contracts.Statistics;

namespace OnlineStore.Wpf.Controls;

public class RevenueChart : FrameworkElement
{
    private const double PlotLeft = 64;
    private const double PlotRight = 8;
    private const double PlotTop = 12;
    private const double PlotBottom = 28;

    public static readonly DependencyProperty PointsProperty =
        DependencyProperty.Register(
            nameof(Points),
            typeof(IReadOnlyList<DailyRevenueDto>),
            typeof(RevenueChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

    private int _hover = -1;

    public IReadOnlyList<DailyRevenueDto>? Points
    {
        get => (IReadOnlyList<DailyRevenueDto>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var points = Points;
        if (points == null || points.Count < 2)
        {
            return;
        }

        var width = ActualWidth - PlotLeft - PlotRight;
        var x = e.GetPosition(this).X - PlotLeft;
        var index = (int)Math.Round(x / width * (points.Count - 1));
        var clamped = Math.Clamp(index, 0, points.Count - 1);
        if (clamped != _hover)
        {
            _hover = clamped;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

        var points = Points;
        if (points == null || points.Count < 2 || ActualWidth < 200 || ActualHeight < 120)
        {
            return;
        }

        var accent = (Color)Application.Current.Resources["AccentColor"];
        var hairline = (Color)Application.Current.Resources["HairlineColor"];
        var muted = (Brush)Application.Current.Resources["TextMuted"];
        var primary = (Brush)Application.Current.Resources["TextPrimary"];
        var card = (Brush)Application.Current.Resources["BgCard"];
        var raised = (Brush)Application.Current.Resources["BgRaised"];
        var mono = new Typeface((FontFamily)Application.Current.Resources["FontMono"], FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        var plotWidth = ActualWidth - PlotLeft - PlotRight;
        var plotHeight = ActualHeight - PlotTop - PlotBottom;
        var max = NiceMax((double)points.Max(p => p.Amount));

        var gridPen = new Pen(new SolidColorBrush(hairline), 1);
        gridPen.Freeze();

        for (var i = 0; i <= 4; i++)
        {
            var y = Math.Round(PlotTop + plotHeight * (1 - i / 4.0)) + 0.5;
            dc.DrawLine(gridPen, new Point(PlotLeft, y), new Point(PlotLeft + plotWidth, y));
            var label = Text(ShortMoney(max * i / 4), mono, 11, muted, dpi);
            dc.DrawText(label, new Point(PlotLeft - 12 - label.Width, y - label.Height / 2));
        }

        var positions = new Point[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var x = PlotLeft + plotWidth * i / (points.Count - 1);
            var y = PlotTop + plotHeight * (1 - (double)points[i].Amount / max);
            positions[i] = new Point(x, y);
        }

        for (var i = 0; i < points.Count; i += 6)
        {
            var label = Text(points[i].Date.ToString("d MMM", Culture), mono, 11, muted, dpi);
            var x = Math.Clamp(positions[i].X - label.Width / 2, PlotLeft - 8, ActualWidth - label.Width);
            dc.DrawText(label, new Point(x, PlotTop + plotHeight + 8));
        }

        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            ctx.BeginFigure(positions[0], false, false);
            for (var i = 0; i < positions.Length - 1; i++)
            {
                var p0 = positions[Math.Max(i - 1, 0)];
                var p1 = positions[i];
                var p2 = positions[i + 1];
                var p3 = positions[Math.Min(i + 2, positions.Length - 1)];
                var c1 = new Point(p1.X + (p2.X - p0.X) / 6, ClampY(p1.Y + (p2.Y - p0.Y) / 6, plotHeight));
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6, ClampY(p2.Y - (p3.Y - p1.Y) / 6, plotHeight));
                ctx.BezierTo(c1, c2, p2, true, true);
            }
        }

        line.Freeze();

        var areaGeometry = new StreamGeometry();
        using (var ctx = areaGeometry.Open())
        {
            ctx.BeginFigure(new Point(positions[0].X, PlotTop + plotHeight), true, true);
            ctx.LineTo(positions[0], false, false);
            for (var i = 0; i < positions.Length - 1; i++)
            {
                var p0 = positions[Math.Max(i - 1, 0)];
                var p1 = positions[i];
                var p2 = positions[i + 1];
                var p3 = positions[Math.Min(i + 2, positions.Length - 1)];
                var c1 = new Point(p1.X + (p2.X - p0.X) / 6, ClampY(p1.Y + (p2.Y - p0.Y) / 6, plotHeight));
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6, ClampY(p2.Y - (p3.Y - p1.Y) / 6, plotHeight));
                ctx.BezierTo(c1, c2, p2, false, true);
            }

            ctx.LineTo(new Point(positions[^1].X, PlotTop + plotHeight), false, false);
        }

        areaGeometry.Freeze();

        var fill = new SolidColorBrush(Color.FromArgb(0x1F, accent.R, accent.G, accent.B));
        fill.Freeze();
        dc.DrawGeometry(fill, null, areaGeometry);

        var linePen = new Pen(new SolidColorBrush(accent), 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        linePen.Freeze();
        dc.DrawGeometry(null, linePen, line);

        if (_hover < 0 || _hover >= points.Count)
        {
            return;
        }

        var hoverPoint = positions[_hover];
        var guidePen = new Pen(new SolidColorBrush(Color.FromArgb(0x59, 0x80, 0x7C, 0x75)), 1) { DashStyle = new DashStyle(new double[] { 3, 3 }, 0) };
        guidePen.Freeze();
        dc.DrawLine(guidePen, new Point(hoverPoint.X, PlotTop), new Point(hoverPoint.X, PlotTop + plotHeight));
        dc.DrawEllipse(card, new Pen(new SolidColorBrush(accent), 2), hoverPoint, 4, 4);

        var tip = Text($"{points[_hover].Date.ToString("d MMM", Culture)}  {points[_hover].Amount.ToString("N0", Culture)} ₽", mono, 12, primary, dpi);
        var tipWidth = tip.Width + 24;
        var tipX = Math.Clamp(hoverPoint.X - tipWidth / 2, PlotLeft, ActualWidth - tipWidth);
        var tipY = Math.Max(hoverPoint.Y - 44, 0);
        dc.DrawRoundedRectangle(raised, new Pen(new SolidColorBrush(hairline), 1), new Rect(tipX, tipY, tipWidth, 28), 6, 6);
        dc.DrawText(tip, new Point(tipX + 12, tipY + 14 - tip.Height / 2));
    }

    private static double ClampY(double y, double plotHeight)
    {
        return Math.Clamp(y, PlotTop, PlotTop + plotHeight);
    }

    private static FormattedText Text(string text, Typeface typeface, double size, Brush brush, double dpi)
    {
        return new FormattedText(text, Culture, FlowDirection.LeftToRight, typeface, size, brush, dpi);
    }

    private static string ShortMoney(double value)
    {
        if (value <= 0)
        {
            return "0";
        }

        return value >= 1000 ? $"{(value / 1000).ToString("0.#", Culture)} тыс." : value.ToString("0", Culture);
    }

    private static double NiceMax(double value)
    {
        if (value <= 0)
        {
            return 1000;
        }

        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)));
        foreach (var step in new[] { 1.0, 1.2, 1.6, 2.0, 2.4, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0 })
        {
            if (value <= step * magnitude)
            {
                return step * magnitude;
            }
        }

        return 10 * magnitude;
    }
}
