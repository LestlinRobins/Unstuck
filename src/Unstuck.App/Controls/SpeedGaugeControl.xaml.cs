using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Unstuck.App.Controls;

public sealed partial class SpeedGaugeControl : UserControl
{
    private const double CenterX = 130;
    private const double CenterY = 130;
    private const double Radius = 104;
    private const double StartAngleDeg = 150; // Bottom-left
    private const double SweepDeg = 240;      // Ends at 390 (bottom-right)

    private static readonly (double Mbps, string Label)[] ScaleTicks =
    [
        (0, "0"),
        (5, "5"),
        (10, "10"),
        (50, "50"),
        (100, "100"),
        (250, "250"),
        (500, "500"),
        (750, "750"),
        (1000, "1000")
    ];

    public static readonly DependencyProperty ValueMbpsProperty =
        DependencyProperty.Register(nameof(ValueMbps), typeof(double), typeof(SpeedGaugeControl),
            new PropertyMetadata(0.0, OnValueChanged));

    public static readonly DependencyProperty PhaseLabelProperty =
        DependencyProperty.Register(nameof(PhaseLabel), typeof(string), typeof(SpeedGaugeControl),
            new PropertyMetadata("Mbps"));

    public static readonly DependencyProperty FormattedValueProperty =
        DependencyProperty.Register(nameof(FormattedValue), typeof(string), typeof(SpeedGaugeControl),
            new PropertyMetadata("0.0"));

    public double ValueMbps
    {
        get => (double)GetValue(ValueMbpsProperty);
        set => SetValue(ValueMbpsProperty, value);
    }

    public string PhaseLabel
    {
        get => (string)GetValue(PhaseLabelProperty);
        set => SetValue(PhaseLabelProperty, value);
    }

    public string FormattedValue
    {
        get => (string)GetValue(FormattedValueProperty);
        private set => SetValue(FormattedValueProperty, value);
    }

    public SpeedGaugeControl()
    {
        InitializeComponent();
        TrackPath.Data = BuildArcGeometry(StartAngleDeg, StartAngleDeg + SweepDeg);
        BuildScaleLabels();
        UpdateGauge(0);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SpeedGaugeControl control)
        {
            control.UpdateGauge((double)e.NewValue);
        }
    }

    private void UpdateGauge(double mbps)
    {
        var clamped = Math.Max(0, mbps);
        FormattedValue = clamped.ToString("F1");

        var norm = NormalizeMbps(clamped);
        NeedleRotate.Angle = -120.0 + (norm * SweepDeg);

        if (norm <= 0.002)
        {
            ActivePath.Data = null;
        }
        else
        {
            ActivePath.Data = BuildArcGeometry(StartAngleDeg, StartAngleDeg + (norm * SweepDeg));
        }
    }

    private static double NormalizeMbps(double mbps)
    {
        if (mbps <= 0) return 0;
        if (mbps >= 1000) return 1;

        for (var i = 0; i < ScaleTicks.Length - 1; i++)
        {
            var (low, _) = ScaleTicks[i];
            var (high, _) = ScaleTicks[i + 1];
            if (mbps <= high)
            {
                var segStart = (double)i / (ScaleTicks.Length - 1);
                var segWidth = 1.0 / (ScaleTicks.Length - 1);
                var t = (mbps - low) / (high - low);
                return segStart + (t * segWidth);
            }
        }

        return 1;
    }

    private void BuildScaleLabels()
    {
        LabelsCanvas.Children.Clear();
        const double labelRadius = 78;

        for (var i = 0; i < ScaleTicks.Length; i++)
        {
            var norm = (double)i / (ScaleTicks.Length - 1);
            var angleDeg = StartAngleDeg + (norm * SweepDeg);
            var pt = PointOnCircle(CenterX, CenterY, labelRadius, angleDeg);

            var tb = new TextBlock
            {
                Text = ScaleTicks[i].Label,
                FontSize = 11,
                Opacity = 0.7
            };
            tb.Measure(new Size(40, 20));
            Canvas.SetLeft(tb, pt.X - (tb.DesiredSize.Width / 2));
            Canvas.SetTop(tb, pt.Y - (tb.DesiredSize.Height / 2));
            LabelsCanvas.Children.Add(tb);
        }
    }

    private static PathGeometry BuildArcGeometry(double startDeg, double endDeg)
    {
        var startPt = PointOnCircle(CenterX, CenterY, Radius, startDeg);
        var endPt = PointOnCircle(CenterX, CenterY, Radius, endDeg);
        var isLargeArc = (endDeg - startDeg) > 180.0;

        var figure = new PathFigure
        {
            StartPoint = startPt,
            IsClosed = false
        };
        figure.Segments.Add(new ArcSegment
        {
            Point = endPt,
            Size = new Size(Radius, Radius),
            IsLargeArc = isLargeArc,
            SweepDirection = SweepDirection.Clockwise
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static Point PointOnCircle(double cx, double cy, double r, double angleDeg)
    {
        var rad = angleDeg * Math.PI / 180.0;
        return new Point(cx + r * Math.Cos(rad), cy + r * Math.Sin(rad));
    }
}
