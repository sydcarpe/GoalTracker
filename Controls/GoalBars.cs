using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace GoalTracker.Controls;

public class TaskProgressBar : Control
{
    public static readonly StyledProperty<double> PercentProperty =
        AvaloniaProperty.Register<TaskProgressBar, double>(nameof(Percent));

    private static readonly IBrush TrackBrush = new SolidColorBrush(Color.Parse("#F6D3E0"));
    private static readonly IBrush FillBrush = new SolidColorBrush(Color.Parse("#C4537A"));

    static TaskProgressBar()
    {
        AffectsRender<TaskProgressBar>(PercentProperty);
    }

    public TaskProgressBar()
    {
        Height = 16;
    }

    public double Percent
    {
        get => GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var radius = bounds.Height / 2;
        context.DrawRectangle(TrackBrush, null, new RoundedRect(bounds, radius));

        var percent = Math.Clamp(Percent, 0, 100) / 100d;
        if (percent <= 0)
            return;

        var fillWidth = Math.Min(bounds.Width, Math.Max(1, bounds.Width * percent));
        var fillBounds = new Rect(0, 0, fillWidth, bounds.Height);
        context.DrawRectangle(FillBrush, null, new RoundedRect(fillBounds, radius));
    }
}

public class TimelineBar : Control
{
    public static readonly StyledProperty<double> PositionProperty =
        AvaloniaProperty.Register<TimelineBar, double>(nameof(Position));

    private static readonly IPen TrackPen = new Pen(
        new SolidColorBrush(Color.Parse("#F0C6D4")),
        6,
        null,
        PenLineCap.Round);
    private static readonly IBrush MarkerBrush = new SolidColorBrush(Color.Parse("#C4537A"));

    static TimelineBar()
    {
        AffectsRender<TimelineBar>(PositionProperty);
    }

    public TimelineBar()
    {
        Height = 20;
    }

    public double Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var midY = height / 2;
        const double inset = 8;
        context.DrawLine(TrackPen, new Point(inset, midY), new Point(Math.Max(inset, width - inset), midY));

        var span = Math.Max(0, width - inset * 2);
        var x = inset + span * (Math.Clamp(Position, 0, 100) / 100d);
        context.DrawEllipse(MarkerBrush, null, new Point(x, midY), 7, 7);
    }
}
