using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalTracker.Models;
using GoalTracker.Services;

namespace GoalTracker.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly string? _savePath;
    private bool _ready;

    public Action? CloseRequested { get; set; }

    public MainViewModel()
        : this(GoalStore.Load(), GoalStore.DefaultPath)
    {
    }

    public MainViewModel(GoalDocument document, string? savePath)
    {
        _savePath = savePath;
        Title = document.Title;
        Description = document.Description;
        ShowTimeline = document.ShowTimeline;
        StartDate = document.StartDate;
        EndDate = document.EndDate;

        foreach (var task in document.Tasks)
        {
            if (string.IsNullOrWhiteSpace(task.Title))
                continue;

            Tasks.Add(CreateTask(task));
        }

        foreach (var note in document.Notes.OrderByDescending(note => note.CreatedAt))
        {
            if (string.IsNullOrWhiteSpace(note.Text))
                continue;

            Notes.Add(CreateNote(note));
        }

        _ready = true;
        RefreshProgress();
        RefreshTimeline();
    }

    public ObservableCollection<TaskItemViewModel> Tasks { get; } = new();

    public ObservableCollection<NoteItemViewModel> Notes { get; } = new();

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDescription))]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial bool ShowTimeline { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowingNotes))]
    [NotifyPropertyChangedFor(nameof(ShowingTasksEmpty))]
    [NotifyPropertyChangedFor(nameof(ShowingNotesEmpty))]
    public partial bool ShowingTasks { get; set; } = true;

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddTaskCommand))]
    public partial string NewTaskText { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddNoteCommand))]
    public partial string NewNoteText { get; set; } = "";

    [ObservableProperty]
    public partial string DraftTitle { get; set; } = "";

    [ObservableProperty]
    public partial string DraftDescription { get; set; } = "";

    [ObservableProperty]
    public partial bool DraftShowTimeline { get; set; } = true;

    [ObservableProperty]
    public partial DateTime? DraftStart { get; set; }

    [ObservableProperty]
    public partial DateTime? DraftEnd { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDateError))]
    public partial string DateError { get; set; } = "";

    public DateOnly? StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public bool ShowingNotes => !ShowingTasks;

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool HasDateError => DateError.Length > 0;

    public bool HasTasks => Tasks.Count > 0;

    public bool HasNotes => Notes.Count > 0;

    public bool ShowingTasksEmpty => ShowingTasks && !HasTasks;

    public bool ShowingNotesEmpty => ShowingNotes && !HasNotes;

    public int TaskCount => Tasks.Count;

    public int CompletedCount => Tasks.Count(task => task.IsCompleted);

    public double ProgressPercent => GoalMath.TaskProgressPercent(CompletedCount, TaskCount);

    public string ProgressLabel
    {
        get
        {
            if (TaskCount == 0)
                return "Add tasks to track progress";

            if (CompletedCount == TaskCount)
            {
                return TaskCount == 1
                    ? "The task is done · 100%"
                    : $"All {TaskCount} tasks done · 100%";
            }

            var noun = TaskCount == 1 ? "task" : "tasks";
            return $"{CompletedCount} of {TaskCount} {noun} · {ProgressPercent:0}%";
        }
    }

    public string StartLabel => StartDate is { } start ? GoalMath.ShortMonthDay(start) : "Start";

    public string EndLabel => EndDate is { } end ? GoalMath.ShortMonthDay(end) : "End";

    public double TimelinePercent =>
        StartDate is { } start && EndDate is { } end
            ? GoalMath.TimelinePercent(DateOnly.FromDateTime(DateTime.Today), start, end)
            : 0;

    public string TimelineHint =>
        StartDate is { } start && EndDate is { } end
            ? $"{GoalMath.RangeYear(start, end)} · the dot is today, not your progress"
            : "The dot is today, not your progress";

    [RelayCommand]
    private void RequestClose() => CloseRequested?.Invoke();

    [RelayCommand]
    private void Escape()
    {
        if (IsEditing)
            CancelEdit();
        else
            RequestClose();
    }

    [RelayCommand]
    private void ShowTasks() => ShowingTasks = true;

    [RelayCommand]
    private void ShowNotes() => ShowingTasks = false;

    [RelayCommand(CanExecute = nameof(CanAddTask))]
    private void AddTask()
    {
        var text = NewTaskText.Trim();
        if (text.Length == 0)
            return;

        Tasks.Add(CreateTask(new GoalTask
        {
            Id = Guid.NewGuid(),
            Title = text,
        }));
        NewTaskText = "";
        OnTaskChanged();
    }

    private bool CanAddTask() => !string.IsNullOrWhiteSpace(NewTaskText);

    [RelayCommand(CanExecute = nameof(CanAddNote))]
    private void AddNote()
    {
        var text = NewNoteText.Trim();
        if (text.Length == 0)
            return;

        Notes.Insert(0, CreateNote(new ProgressNote
        {
            Id = Guid.NewGuid(),
            Text = text,
            CreatedAt = DateTimeOffset.Now,
        }));
        NewNoteText = "";
        RefreshNotes();
        Save();
    }

    private bool CanAddNote() => !string.IsNullOrWhiteSpace(NewNoteText);

    [RelayCommand]
    private void BeginEdit()
    {
        DraftTitle = Title;
        DraftDescription = Description;
        DraftShowTimeline = ShowTimeline;
        DraftStart = ToPickerDate(StartDate);
        DraftEnd = ToPickerDate(EndDate);
        DateError = "";
        IsEditing = true;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        DateError = "";
        IsEditing = false;
    }

    [RelayCommand]
    private void SaveGoal()
    {
        var title = DraftTitle.Trim();
        if (title.Length == 0)
        {
            DateError = "Give the goal a name.";
            return;
        }

        var start = ToDate(DraftStart);
        var end = ToDate(DraftEnd);
        if (DraftShowTimeline && (start is null || end is null))
        {
            DateError = "Add a start and an end, or turn the timeline off.";
            return;
        }

        if (start is not null && end is not null && end < start)
        {
            DateError = "The end date is before the start date.";
            return;
        }

        Title = title;
        Description = DraftDescription.Trim();
        ShowTimeline = DraftShowTimeline;
        StartDate = start;
        EndDate = end;
        DateError = "";
        IsEditing = false;
        RefreshTimeline();
        Save();
    }

    private TaskItemViewModel CreateTask(GoalTask task) =>
        new(task, RemoveTask, OnTaskChanged);

    private NoteItemViewModel CreateNote(ProgressNote note) =>
        new(note, RemoveNote);

    private void RemoveTask(TaskItemViewModel task)
    {
        Tasks.Remove(task);
        OnTaskChanged();
    }

    private void RemoveNote(NoteItemViewModel note)
    {
        Notes.Remove(note);
        RefreshNotes();
        Save();
    }

    private void OnTaskChanged()
    {
        if (!_ready)
            return;

        RefreshProgress();
        Save();
    }

    private void RefreshProgress()
    {
        OnPropertyChanged(nameof(TaskCount));
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(ProgressLabel));
        OnPropertyChanged(nameof(HasTasks));
        OnPropertyChanged(nameof(ShowingTasksEmpty));
    }

    private void RefreshNotes()
    {
        OnPropertyChanged(nameof(HasNotes));
        OnPropertyChanged(nameof(ShowingNotesEmpty));
    }

    private void RefreshTimeline()
    {
        OnPropertyChanged(nameof(StartLabel));
        OnPropertyChanged(nameof(EndLabel));
        OnPropertyChanged(nameof(TimelinePercent));
        OnPropertyChanged(nameof(TimelineHint));
    }

    private void Save()
    {
        if (_savePath is null)
            return;

        GoalStore.Save(new GoalDocument
        {
            Title = Title,
            Description = Description,
            ShowTimeline = ShowTimeline,
            StartDate = StartDate,
            EndDate = EndDate,
            Tasks = Tasks.Select(task => task.ToModel()).ToList(),
            Notes = Notes.Select(note => note.ToModel()).ToList(),
        }, _savePath);
    }

    private static DateOnly? ToDate(DateTime? value) =>
        value is { } date ? DateOnly.FromDateTime(date) : null;

    private static DateTime? ToPickerDate(DateOnly? value) =>
        value?.ToDateTime(TimeOnly.MinValue);
}
