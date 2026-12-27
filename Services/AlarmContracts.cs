using FastAlarm.Models;

namespace FastAlarm.Services;

public sealed record AddAlarmResult(AlarmItem Alarm, bool Deduplicated);

public interface IAlarmStore
{
    IReadOnlyList<AlarmItem> GetAll();
    AlarmItem? GetById(Guid id);
    AddAlarmResult AddOrUpdateDeduplicated(AlarmItem candidate);
    void Update(AlarmItem alarm);
    int DeleteMany(IEnumerable<Guid> ids);
    int DeleteAll();
}

public interface IAlarmSettingsStore
{
    AlarmSettings Get();
    void Save(AlarmSettings settings);
}

public interface IAlarmScheduler
{
    void Schedule(AlarmItem alarm);
    void Cancel(Guid alarmId);
    void RescheduleAll(IEnumerable<AlarmItem> alarms);
    void NotifyTileChanged();
}

public interface ISoundPickerService
{
    Task<(string Uri, string DisplayName)?> PickCustomMp3Async();
}

public interface ITimePickerService
{
    Task<(int Hour, int Minute)?> PickTimeAsync(int initialHour, int initialMinute);
}

public interface IQuickSettingsTileHelper
{
    Task<string> RequestAddTileAsync();
}
