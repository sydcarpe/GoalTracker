using System.Text.Json;
using GoalTracker.Models;

namespace GoalTracker.Services;

public static class GoalStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static string DefaultPath
    {
        get
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GoalTracker");
            return Path.Combine(directory, "goal.json");
        }
    }

    public static GoalDocument Load() => Load(DefaultPath);

    public static GoalDocument Load(string path)
    {
        try
        {
            if (!File.Exists(path))
                return GoalDocument.CreateNew(DateOnly.FromDateTime(DateTime.Today));

            var json = File.ReadAllText(path);
            var document = JsonSerializer.Deserialize<GoalDocument>(json, JsonOptions)
                ?? GoalDocument.CreateNew(DateOnly.FromDateTime(DateTime.Today));
            document.Tasks ??= [];
            document.Notes ??= [];
            document.Description ??= "";
            if (string.IsNullOrWhiteSpace(document.Title))
                document.Title = "My Goal";
            return document;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return GoalDocument.CreateNew(DateOnly.FromDateTime(DateTime.Today));
        }
    }

    public static void Save(GoalDocument document) => Save(document, DefaultPath);

    public static void Save(GoalDocument document, string path)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(document, JsonOptions);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not save goal: {ex.Message}");
        }
    }
}
