using System.Text.Json;
using FastAlarm.Models;

namespace FastAlarm.Services;

public sealed class JsonAlarmStore : IAlarmStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _gate = new();
    private List<AlarmItem> _alarms;

    public JsonAlarmStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "alarms.json");
        _alarms = LoadFromDisk();
    }

    public IReadOnlyList<AlarmItem> GetAll()
    {
        lock (_gate)
        {
            return _alarms
                .OrderBy(a => a.Hour)
                .ThenBy(a => a.Minute)
                .ToList();
        }
    }

    public AlarmItem? GetById(Guid id)
    {
        lock (_gate)
        {
            return _alarms.FirstOrDefault(a => a.Id == id);
        }
    }

    public AddAlarmResult AddOrUpdateDeduplicated(AlarmItem candidate)
    {
        lock (_gate)
        {
            // Issue B fix: prevent creating hundreds of duplicate alarms for the same time & repeat schedule.
            var existing = _alarms.FirstOrDefault(a =>
                a.Hour == candidate.Hour &&
                a.Minute == candidate.Minute &&
                a.RepeatDays == candidate.RepeatDays);

            if (existing is not null)
            {
                existing.IsEnabled = true;
                if (!string.IsNullOrWhiteSpace(candidate.Label))
                {
                    existing.Label = candidate.Label;
                }
                if (!string.IsNullOrWhiteSpace(candidate.SoundUri))
                {
                    existing.SoundUri = candidate.SoundUri;
                    existing.SoundName = candidate.SoundName;
                }
                existing.Vibrate = candidate.Vibrate;
                SaveToDisk();
                return new AddAlarmResult(existing, Deduplicated: true);
            }

            _alarms.Add(candidate);
            SaveToDisk();
            return new AddAlarmResult(candidate, Deduplicated: false);
        }
    }

    public void Update(AlarmItem alarm)
    {
        lock (_gate)
        {
            var index = _alarms.FindIndex(a => a.Id == alarm.Id);
            if (index >= 0)
            {
                _alarms[index] = alarm;
                SaveToDisk();
            }
        }
    }

    public int DeleteMany(IEnumerable<Guid> ids)
    {
        lock (_gate)
        {
            var idSet = ids.ToHashSet();
            int removed = _alarms.RemoveAll(a => idSet.Contains(a.Id));
            if (removed > 0)
            {
                SaveToDisk();
            }
            return removed;
        }
    }

    public int DeleteAll()
    {
        lock (_gate)
        {
            int count = _alarms.Count;
            if (count > 0)
            {
                _alarms.Clear();
                SaveToDisk();
            }
            return count;
        }
    }

    private List<AlarmItem> LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return [];
            }

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<AlarmItem>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void SaveToDisk()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(_alarms, JsonOptions);
        File.WriteAllText(_filePath, json);
    }
}
