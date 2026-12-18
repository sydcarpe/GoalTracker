using Avalonia;
using Avalonia.Headless;
using GoalTracker.Models;
using GoalTracker.Services;

var failures = new List<string>();

void Check(bool condition, string message)
{
    if (!condition)
        failures.Add(message);
}

void Near(double actual, double expected, string message)
{
    if (Math.Abs(actual - expected) > 0.001)
        failures.Add($"{message}: {actual} != {expected}");
}

Near(GoalMath.TaskProgressPercent(0, 0), 0, "no tasks");
Near(GoalMath.TaskProgressPercent(0, 4), 0, "none done");
Near(GoalMath.TaskProgressPercent(2, 4), 50, "half done");
Near(GoalMath.TaskProgressPercent(4, 4), 100, "all done");
Near(GoalMath.TaskProgressPercent(5, 4), 100, "clamped");
Near(GoalMath.TaskProgressPercent(-1, 4), 0, "negative completed");

var start = new DateOnly(2027, 1, 1);
var end = new DateOnly(2027, 7, 31);
Near(GoalMath.TimelinePercent(new DateOnly(2026, 12, 18), start, end), 0, "before start");
Near(GoalMath.TimelinePercent(start, start, end), 0, "on start");
Near(GoalMath.TimelinePercent(end, start, end), 100, "on end");
Near(GoalMath.TimelinePercent(new DateOnly(2027, 8, 1), start, end), 100, "after end");
Near(GoalMath.TimelinePercent(new DateOnly(2027, 1, 2), start, new DateOnly(2027, 1, 11)), 10, "one day of ten");
Near(GoalMath.TimelinePercent(new DateOnly(2027, 2, 1), end, start), 0, "end before start");

var december = GoalMath.DefaultRange(new DateOnly(2026, 12, 18));
Check(december.Start == new DateOnly(2027, 1, 1), "December starts next January");
Check(december.End == new DateOnly(2027, 7, 31), "December ends in July");

var march = GoalMath.DefaultRange(new DateOnly(2027, 3, 1));
Check(march.Start == new DateOnly(2027, 1, 1) && march.End == new DateOnly(2027, 7, 31), "March stays in 2027");

var august = GoalMath.DefaultRange(new DateOnly(2027, 8, 1));
Check(august.Start == new DateOnly(2028, 1, 1) && august.End == new DateOnly(2028, 7, 31), "August rolls forward");

Check(GoalMath.ShortMonthDay(new DateOnly(2027, 1, 1)) == "Jan 1", "start label");
Check(GoalMath.ShortMonthDay(new DateOnly(2027, 7, 31)) == "Jul 31", "end label");
Check(GoalMath.RangeYear(start, end) == "2027", "same year");

var directory = Path.Combine(Path.GetTempPath(), "goal-tracker-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
var path = Path.Combine(directory, "goal.json");
try
{
    var missing = GoalStore.Load(path);
    Check(missing.Title == "My Goal", "missing file title");
    Check(missing.ShowTimeline, "timeline starts on");
    Check(missing.StartDate == GoalMath.DefaultRange(DateOnly.FromDateTime(DateTime.Today)).Start, "default start");

    var noteTime = new DateTimeOffset(2027, 1, 3, 15, 4, 0, TimeSpan.Zero);
    GoalStore.Save(new GoalDocument
    {
        Title = "Run a 10K",
        Description = "Finish comfortably.",
        ShowTimeline = true,
        StartDate = start,
        EndDate = end,
        Tasks =
        [
            new GoalTask { Id = Guid.NewGuid(), Title = "Buy shoes", IsCompleted = true },
            new GoalTask { Id = Guid.NewGuid(), Title = "Run three times a week", IsCompleted = false },
        ],
        Notes =
        [
            new ProgressNote { Id = Guid.NewGuid(), Text = "Signed up.", CreatedAt = noteTime },
        ],
    }, path);

    var loaded = GoalStore.Load(path);
    Check(loaded.Title == "Run a 10K", "title roundtrip");
    Check(loaded.Description == "Finish comfortably.", "description roundtrip");
    Check(loaded.StartDate == start && loaded.EndDate == end, "dates roundtrip");
    Check(loaded.Tasks.Count == 2 && loaded.Tasks[0].IsCompleted && !loaded.Tasks[1].IsCompleted, "tasks roundtrip");
    Check(loaded.Notes.Count == 1 && loaded.Notes[0].Text == "Signed up." && loaded.Notes[0].CreatedAt == noteTime, "notes roundtrip");
}
finally
{
    if (Directory.Exists(directory))
        Directory.Delete(directory, recursive: true);
}

var sample = new GoalDocument
{
    Title = "Run a 10K",
    Description = "Finish a 10K comfortably, without walking the last mile.",
    ShowTimeline = true,
    StartDate = new DateOnly(2027, 1, 1),
    EndDate = new DateOnly(2027, 7, 31),
    Tasks =
    [
        new GoalTask { Id = Guid.NewGuid(), Title = "Buy shoes that fit", IsCompleted = true },
        new GoalTask { Id = Guid.NewGuid(), Title = "Run three times a week", IsCompleted = true },
        new GoalTask { Id = Guid.NewGuid(), Title = "Complete a 5K", IsCompleted = false },
        new GoalTask { Id = Guid.NewGuid(), Title = "Run the 10K", IsCompleted = false },
    ],
    Notes =
    [
        new ProgressNote
        {
            Id = Guid.NewGuid(),
            Text = "Signed up for the July race.",
            CreatedAt = new DateTimeOffset(2026, 12, 18, 13, 40, 0, TimeSpan.Zero),
        },
    ],
};

var preview = new GoalTracker.ViewModels.MainViewModel(sample, savePath: null);
Near(preview.ProgressPercent, 50, "view model uses tasks");
Check(preview.ProgressLabel.Contains("2 of 4"), preview.ProgressLabel);

try
{
    RenderPreviews();
}
catch (Exception ex)
{
    failures.Add($"preview render failed: {ex}");
}

if (failures.Count > 0)
{
    foreach (var failure in failures)
        Console.Error.WriteLine(failure);
    Environment.Exit(1);
}

Console.WriteLine("Goal tracker checks passed.");

static void RenderPreviews()
{
    Avalonia.AppBuilder.Configure<GoalTracker.App>()
        .UseSkia()
        .UseHeadless(new Avalonia.Headless.AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = false,
            ShouldRenderOnUIThread = true,
        })
        .SetupWithoutStarting();

    var populated = new GoalDocument
    {
        Title = "Run a 10K",
        Description = "Finish a 10K comfortably, without walking the last mile.",
        ShowTimeline = true,
        StartDate = new DateOnly(2027, 1, 1),
        EndDate = new DateOnly(2027, 7, 31),
        Tasks =
        [
            new GoalTask { Id = Guid.NewGuid(), Title = "Buy shoes that fit", IsCompleted = true },
            new GoalTask { Id = Guid.NewGuid(), Title = "Run three times a week", IsCompleted = true },
            new GoalTask { Id = Guid.NewGuid(), Title = "Complete a 5K", IsCompleted = false },
            new GoalTask { Id = Guid.NewGuid(), Title = "Run the 10K", IsCompleted = false },
        ],
        Notes =
        [
            new ProgressNote
            {
                Id = Guid.NewGuid(),
                Text = "Signed up for the July race.",
                CreatedAt = new DateTimeOffset(2026, 12, 18, 13, 40, 0, TimeSpan.Zero),
            },
        ],
    };

    SaveFrame(new GoalTracker.ViewModels.MainViewModel(populated, null), "/tmp/goal-tasks.png");

    var notes = new GoalTracker.ViewModels.MainViewModel(populated, null);
    notes.ShowNotesCommand.Execute(null);
    SaveFrame(notes, "/tmp/goal-notes.png");

    var editing = new GoalTracker.ViewModels.MainViewModel(populated, null);
    editing.BeginEditCommand.Execute(null);
    SaveFrame(editing, "/tmp/goal-edit.png");

    SaveFrame(new GoalTracker.ViewModels.MainViewModel(GoalDocument.CreateNew(new DateOnly(2026, 12, 18)), null), "/tmp/goal-empty.png");
}

static void SaveFrame(GoalTracker.ViewModels.MainViewModel viewModel, string path)
{
    var window = new GoalTracker.Views.MainWindow
    {
        DataContext = viewModel,
        WindowState = Avalonia.Controls.WindowState.Normal,
        Width = 800,
        Height = 444,
        WindowDecorations = Avalonia.Controls.WindowDecorations.None,
    };
    window.Show();
    Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
    var frame = window.CaptureRenderedFrame();
    if (frame is null)
        throw new InvalidOperationException($"no frame for {path}");

    frame.Save(path, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    window.Close();
    Console.WriteLine($"wrote {path} {frame.PixelSize}");
}
