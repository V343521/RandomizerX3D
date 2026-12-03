using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace RandomizerX3D.Controls;

public record WheelSegment(Guid Id, string Label, double Weight, Color Color);

public class RouletteWheelControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<WheelSegment>> SegmentsProperty =
        AvaloniaProperty.Register<RouletteWheelControl, IReadOnlyList<WheelSegment>>(
            nameof(Segments), Array.Empty<WheelSegment>());

    public static readonly StyledProperty<double> CurrentAngleProperty =
        AvaloniaProperty.Register<RouletteWheelControl, double>(nameof(CurrentAngle), 0.0);

    public IReadOnlyList<WheelSegment> Segments
    {
        get => GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    public double CurrentAngle
    {
        get => GetValue(CurrentAngleProperty);
        set => SetValue(CurrentAngleProperty, value);
    }

    static RouletteWheelControl()
    {
        AffectsRender<RouletteWheelControl>(SegmentsProperty, CurrentAngleProperty);
    }
    public async Task SpinToSegmentAsync(Guid targetId, TimeSpan duration)
    {
        if (Segments == null || Segments.Count == 0) return;

        double totalWeight = Segments.Sum(s => s.Weight);
        double startDeg = 0;
        double targetCenterDeg = 0;

        foreach (var seg in Segments)
        {
            double sweep = (seg.Weight / totalWeight) * 360.0;
            if (seg.Id == targetId)
            {
                targetCenterDeg = startDeg + sweep / 2.0;
                break;
            }
            startDeg += sweep;
        }
        double initialAngle = CurrentAngle % 360;
        double destinationAngle = 360 * 5 + (360 - targetCenterDeg);

        int fps = 60;
        int totalFrames = (int)(duration.TotalSeconds * fps);

        for (int frame = 1; frame <= totalFrames; frame++)
        {
            double t = (double)frame / totalFrames;
            double easeOut = 1 - Math.Pow(1 - t, 3);
            CurrentAngle = initialAngle + (destinationAngle - initialAngle) * easeOut;
            await Task.Delay(1000 / fps);
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Segments == null || Segments.Count == 0) return;

        double radius = Math.Min(Bounds.Width, Bounds.Height) / 2.0 - 15;
        if (radius <= 10) return;

        var center = new Point(Bounds.Width / 2.0, Bounds.Height / 2.0);
        double totalWeight = Segments.Sum(s => s.Weight);
        double currentStartAngle = CurrentAngle;

        foreach (var seg in Segments)
        {
            double sweepAngle = (seg.Weight / totalWeight) * 360.0;
            DrawSector(context, center, radius, currentStartAngle, sweepAngle, seg);
            currentStartAngle += sweepAngle;
        }
        var pointer = new PolylineGeometry(new[]
        {
            new Point(center.X + radius - 5, center.Y),
            new Point(center.X + radius + 18, center.Y - 12),
            new Point(center.X + radius + 18, center.Y + 12)
        }, true);
        context.DrawGeometry(Brushes.Crimson, new Pen(Brushes.White, 2), pointer);
    }

    private void DrawSector(DrawingContext context, Point center, double radius,
                            double startDeg, double sweepDeg, WheelSegment seg)
    {
        double startRad = startDeg * Math.PI / 180.0;
        double endRad = (startDeg + sweepDeg) * Math.PI / 180.0;

        var p1 = new Point(center.X + radius * Math.Cos(startRad), center.Y + radius * Math.Sin(startRad));
        var p2 = new Point(center.X + radius * Math.Cos(endRad), center.Y + radius * Math.Sin(endRad));

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(center, true);
            ctx.LineTo(p1);
            ctx.ArcTo(p2, new Size(radius, radius), 0, sweepDeg > 180, SweepDirection.Clockwise);
            ctx.EndFigure(true);
        }

        context.DrawGeometry(new SolidColorBrush(seg.Color), new Pen(Brushes.White, 1.5), geometry);
        double midRad = (startDeg + sweepDeg / 2.0) * Math.PI / 180.0;
        var text = new FormattedText(seg.Label, System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, Typeface.Default, 13, Brushes.White);

        using (context.PushTransform(Matrix.CreateRotation(midRad) * Matrix.CreateTranslation(center.X, center.Y)))
        {
            context.DrawText(text, new Point(radius * 0.45, -text.Height / 2));
        }
    }
}
