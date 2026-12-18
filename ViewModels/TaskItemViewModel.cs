using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalTracker.Models;

namespace GoalTracker.ViewModels;

public partial class TaskItemViewModel : ViewModelBase
{
    private readonly Action<TaskItemViewModel> _remove;
    private readonly Action _changed;

    public TaskItemViewModel(GoalTask task, Action<TaskItemViewModel> remove, Action changed)
    {
        _remove = remove;
        _changed = changed;
        Id = task.Id == Guid.Empty ? Guid.NewGuid() : task.Id;
        Title = task.Title;
        IsCompleted = task.IsCompleted;
    }

    public Guid Id { get; }

    public string Title { get; }

    [ObservableProperty]
    public partial bool IsCompleted { get; set; }

    partial void OnIsCompletedChanged(bool value) => _changed();

    [RelayCommand]
    private void Remove() => _remove(this);

    public GoalTask ToModel() => new()
    {
        Id = Id,
        Title = Title,
        IsCompleted = IsCompleted,
    };
}
