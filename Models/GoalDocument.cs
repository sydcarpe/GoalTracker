using GoalTracker.Services;

namespace GoalTracker.Models;

public sealed class GoalDocument
{
    public string Title { get; set; } = "My Goal";

    public string Description { get; set; } = "";

    public bool ShowTimeline { get; set; } = true;

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public List<GoalTask> Tasks { get; set; } = [];

    public List<ProgressNote> Notes { get; set; } = [];

    public static GoalDocument CreateNew(DateOnly today)
    {
        var (start, end) = GoalMath.DefaultRange(today);
        return new GoalDocument
        {
            StartDate = start,
            EndDate = end,
        };
    }
}

public sealed class GoalTask
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public bool IsCompleted { get; set; }
}

public sealed class ProgressNote
{
    public Guid Id { get; set; }

    public string Text { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
