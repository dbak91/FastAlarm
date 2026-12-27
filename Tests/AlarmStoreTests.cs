using FastAlarm.Models;
using FastAlarm.Services;
using Xunit;

namespace FastAlarm.Tests;

public sealed class AlarmStoreTests : IDisposable
{
    private readonly string _tempFile = Path.Combine(Path.GetTempPath(), $"fastalarm-test-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        if (File.Exists(_tempFile))
        {
            File.Delete(_tempFile);
        }
    }

    [Fact]
    public void AddOrUpdateDeduplicated_PreventsDuplicateAlarmsForSameTimeAndDays()
    {
        var store = new JsonAlarmStore(_tempFile);

        var first = store.AddOrUpdateDeduplicated(new AlarmItem
        {
            Hour = 8,
            Minute = 30,
            RepeatDays = AlarmDays.None,
            Label = "Wake up",
            IsEnabled = false
        });

        var second = store.AddOrUpdateDeduplicated(new AlarmItem
        {
            Hour = 8,
            Minute = 30,
            RepeatDays = AlarmDays.None,
            Label = "Work",
            SoundUri = "content://media/external/audio/123",
            SoundName = "my_song.mp3"
        });

        Assert.False(first.Deduplicated);
        Assert.True(second.Deduplicated);
        Assert.Single(store.GetAll());

        var saved = store.GetAll()[0];
        Assert.True(saved.IsEnabled);
        Assert.Equal("Work", saved.Label);
        Assert.Equal("my_song.mp3", saved.SoundName);
    }

    [Fact]
    public void DeleteMany_And_DeleteAll_RemoveAlarmsCleanly()
    {
        var store = new JsonAlarmStore(_tempFile);
        var a1 = store.AddOrUpdateDeduplicated(new AlarmItem { Hour = 7, Minute = 0 }).Alarm;
        var a2 = store.AddOrUpdateDeduplicated(new AlarmItem { Hour = 8, Minute = 30 }).Alarm;
        var a3 = store.AddOrUpdateDeduplicated(new AlarmItem { Hour = 9, Minute = 15 }).Alarm;

        int deleted = store.DeleteMany([a1.Id, a3.Id]);
        Assert.Equal(2, deleted);
        Assert.Single(store.GetAll());
        Assert.Equal(a2.Id, store.GetAll()[0].Id);

        int cleared = store.DeleteAll();
        Assert.Equal(1, cleared);
        Assert.Empty(store.GetAll());
    }

    [Fact]
    public void GetNextTriggerLocal_HandlesOneShotAndRepeatingWeekdays()
    {
        var fridayMorning = new DateTime(2026, 12, 25, 9, 0, 0, DateTimeKind.Local); // Friday 09:00

        var oneShot = new AlarmItem { Hour = 8, Minute = 30, RepeatDays = AlarmDays.None };
        Assert.Equal(new DateTime(2026, 12, 26, 8, 30, 0, DateTimeKind.Local),
            AlarmTimeCalculator.GetNextTriggerLocal(oneShot, fridayMorning));

        var weekdays = new AlarmItem { Hour = 8, Minute = 30, RepeatDays = AlarmDays.Weekdays };
        // Next weekday after Friday 09:00 is Monday Dec 28
        Assert.Equal(new DateTime(2026, 12, 28, 8, 30, 0, DateTimeKind.Local),
            AlarmTimeCalculator.GetNextTriggerLocal(weekdays, fridayMorning));
    }

    [Fact]
    public void JsonAlarmSettingsStore_PersistsDefaultMp3AndVibrate()
    {
        var settingsPath = Path.Combine(Path.GetTempPath(), $"fastalarm-settings-{Guid.NewGuid():N}.json");
        try
        {
            var store = new JsonAlarmSettingsStore(settingsPath);
            store.Save(new AlarmSettings
            {
                DefaultSoundUri = "content://media/external/audio/999",
                DefaultSoundName = "morning_theme.mp3",
                DefaultVibrate = false
            });

            var reloaded = new JsonAlarmSettingsStore(settingsPath).Get();
            Assert.Equal("content://media/external/audio/999", reloaded.DefaultSoundUri);
            Assert.Equal("morning_theme.mp3", reloaded.DefaultSoundName);
            Assert.False(reloaded.DefaultVibrate);
        }
        finally
        {
            if (File.Exists(settingsPath)) File.Delete(settingsPath);
        }
    }
}
