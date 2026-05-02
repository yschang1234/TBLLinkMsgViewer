using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Wpf.Services;

public sealed class AppSettingsStore
{
    private const string AppFolderName = "TblLinkMsgViewer";
    private const string SettingsFileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static string SettingsFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppFolderName,
            SettingsFileName);

    public PersistedAppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return new PersistedAppSettings();

            var json = File.ReadAllText(SettingsFilePath);
            return JsonSerializer.Deserialize<PersistedAppSettings>(json, JsonOptions)
                   ?? new PersistedAppSettings();
        }
        catch
        {
            // Corrupted/invalid settings should not block app startup.
            return new PersistedAppSettings();
        }
    }

    public void Save(PersistedAppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(SettingsFilePath)!;
        Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsFilePath, json);
    }
}

public sealed class PersistedAppSettings
{
    public SerialPortSettings Channel1 { get; set; } = new();
    public SerialPortSettings Channel2 { get; set; } = new();
}
