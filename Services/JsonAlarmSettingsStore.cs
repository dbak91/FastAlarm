using System.Text.Json;
using FastAlarm.Models;

namespace FastAlarm.Services;

public sealed class JsonAlarmSettingsStore : IAlarmSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _gate = new();
    private AlarmSettings _settings;

    public JsonAlarmSettingsStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "alarm_settings.json");
        _settings = LoadFromDisk();
    }

    public AlarmSettings Get()
    {
        lock (_gate)
        {
            return new AlarmSettings
            {
                DefaultSoundUri = _settings.DefaultSoundUri,
                DefaultSoundName = _settings.DefaultSoundName,
                DefaultVibrate = _settings.DefaultVibrate
            };
        }
    }

    public void Save(AlarmSettings settings)
    {
        lock (_gate)
        {
            _settings = new AlarmSettings
            {
                DefaultSoundUri = settings.DefaultSoundUri,
                DefaultSoundName = settings.DefaultSoundName,
                DefaultVibrate = settings.DefaultVibrate
            };

            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(_filePath, JsonSerializer.Serialize(_settings, JsonOptions));
        }
    }

    private AlarmSettings LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new AlarmSettings();
            }

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AlarmSettings>(json, JsonOptions) ?? new AlarmSettings();
        }
        catch
        {
            return new AlarmSettings();
        }
    }
}
