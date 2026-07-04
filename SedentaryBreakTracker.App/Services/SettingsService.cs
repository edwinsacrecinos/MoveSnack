using System.IO;
using System.Text.Json;
using SedentaryBreakTracker.App.Models;

namespace SedentaryBreakTracker.App.Services;

public interface ISettingsService
{
    AppSettings LoadSettings();
    void SaveSettings(AppSettings settings);
    void SaveCurrentSession(WorkSession session);
    WorkSession? LoadCurrentSession();
    bool HasCurrentSession();
    void ClearCurrentSession();
    string GetSessionPath();
}

public class SettingsService : ISettingsService
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public AppSettings LoadSettings()
    {
        EnsureDirectories();
        var path = GetSettingsPath();
        if (!File.Exists(path))
        {
            var defaults = CreateDefaultSettings();
            SaveSettings(defaults);
            return defaults;
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? CreateDefaultSettings();
    }

    public void SaveSettings(AppSettings settings)
    {
        EnsureDirectories();
        if (string.IsNullOrWhiteSpace(settings.ExportFolder))
        {
            settings.ExportFolder = GetLogsFolder();
        }

        File.WriteAllText(GetSettingsPath(), JsonSerializer.Serialize(settings, _jsonOptions));
    }

    public void SaveCurrentSession(WorkSession session)
    {
        EnsureDirectories();
        File.WriteAllText(GetSessionPath(), JsonSerializer.Serialize(session, _jsonOptions));
    }

    public WorkSession? LoadCurrentSession()
    {
        EnsureDirectories();
        var path = GetSessionPath();
        if (!File.Exists(path))
        {
            return null;
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<WorkSession>(json, _jsonOptions);
    }

    public bool HasCurrentSession() => File.Exists(GetSessionPath());

    public void ClearCurrentSession()
    {
        var path = GetSessionPath();
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public string GetSessionPath()
    {
        EnsureDirectories();
        return Path.Combine(GetAppFolder(), "current_session.json");
    }

    private string GetSettingsPath() => Path.Combine(GetAppFolder(), "settings.json");

    private AppSettings CreateDefaultSettings() => new()
    {
        ExportFolder = GetLogsFolder()
    };

    private void EnsureDirectories()
    {
        Directory.CreateDirectory(GetAppFolder());
        Directory.CreateDirectory(GetLogsFolder());
    }

    private string GetAppFolder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MoveSnack");

    private string GetLogsFolder() => Path.Combine(GetAppFolder(), "Logs");
}
