using CommunityToolkit.Mvvm.Input;
using GoalTracker.Models;

namespace GoalTracker.ViewModels;

public partial class NoteItemViewModel : ViewModelBase
{
    private readonly Action<NoteItemViewModel> _remove;

    public NoteItemViewModel(ProgressNote note, Action<NoteItemViewModel> remove)
    {
        _remove = remove;
        Id = note.Id == Guid.Empty ? Guid.NewGuid() : note.Id;
        Text = note.Text;
        CreatedAt = note.CreatedAt == default ? DateTimeOffset.Now : note.CreatedAt;
    }

    public Guid Id { get; }

    public string Text { get; }

    public DateTimeOffset CreatedAt { get; }

    public string WhenLabel => CreatedAt.ToLocalTime().ToString("MMM d, yyyy · h:mm tt");

    [RelayCommand]
    private void Remove() => _remove(this);

    public ProgressNote ToModel() => new()
    {
        Id = Id,
        Text = Text,
        CreatedAt = CreatedAt,
    };
}
