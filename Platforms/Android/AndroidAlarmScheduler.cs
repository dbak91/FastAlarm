using Android.App;
using Android.Content;
using Android.Service.QuickSettings;
using FastAlarm.Models;
using FastAlarm.Services;

namespace FastAlarm.Platforms.Android;

public sealed class AndroidAlarmScheduler : IAlarmScheduler
{
    private readonly Context _context;

    public AndroidAlarmScheduler(Context? context = null)
    {
        _context = context ?? global::Android.App.Application.Context;
    }

    public void Schedule(AlarmItem alarm)
    {
        Cancel(alarm.Id);
        if (!alarm.IsEnabled)
        {
            NotifyTileChanged();
            return;
        }

        var alarmManager = _context.GetSystemService(Context.AlarmService) as AlarmManager;
        if (alarmManager is null)
        {
            return;
        }

        var nextLocal = AlarmTimeCalculator.GetNextTriggerLocal(alarm, DateTime.Now);
        var triggerUtcMs = new DateTimeOffset(nextLocal).ToUnixTimeMilliseconds();

        var settings = new JsonAlarmSettingsStore().Get();
        var effectiveSoundUri = alarm.SoundUri ?? settings.DefaultSoundUri;

        var triggerIntent = new Intent(_context, typeof(AlarmReceiver));
        triggerIntent.SetAction(AlarmReceiver.ActionTriggerAlarm);
        triggerIntent.PutExtra(AlarmReceiver.ExtraAlarmId, alarm.Id.ToString());
        triggerIntent.PutExtra(AlarmReceiver.ExtraAlarmLabel, alarm.Label);
        triggerIntent.PutExtra(AlarmReceiver.ExtraAlarmTime, alarm.TimeDisplay);
        triggerIntent.PutExtra(AlarmReceiver.ExtraSoundUri, effectiveSoundUri);
        triggerIntent.PutExtra(AlarmReceiver.ExtraVibrate, alarm.Vibrate);

        var pending = PendingIntent.GetBroadcast(
            _context,
            GetRequestCode(alarm.Id),
            triggerIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

        var showIntent = PendingIntent.GetActivity(
            _context,
            0,
            new Intent(_context, typeof(MainActivity)),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var info = new AlarmManager.AlarmClockInfo(triggerUtcMs, showIntent);
        alarmManager.SetAlarmClock(info, pending);

        NotifyTileChanged();
    }

    public void Cancel(Guid alarmId)
    {
        var alarmManager = _context.GetSystemService(Context.AlarmService) as AlarmManager;
        if (alarmManager is null)
        {
            return;
        }

        var triggerIntent = new Intent(_context, typeof(AlarmReceiver));
        triggerIntent.SetAction(AlarmReceiver.ActionTriggerAlarm);

        var pending = PendingIntent.GetBroadcast(
            _context,
            GetRequestCode(alarmId),
            triggerIntent,
            PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);

        if (pending is not null)
        {
            alarmManager.Cancel(pending);
            pending.Cancel();
        }

        NotifyTileChanged();
    }

    public void RescheduleAll(IEnumerable<AlarmItem> alarms)
    {
        foreach (var alarm in alarms)
        {
            if (alarm.IsEnabled)
            {
                Schedule(alarm);
            }
            else
            {
                Cancel(alarm.Id);
            }
        }

        NotifyTileChanged();
    }

    public void ScheduleSnooze(string? label, string? soundUri, bool vibrate, int snoozeMinutes = 9)
    {
        var alarmManager = _context.GetSystemService(Context.AlarmService) as AlarmManager;
        if (alarmManager is null)
        {
            return;
        }

        var nextLocal = DateTime.Now.AddMinutes(snoozeMinutes);
        var triggerUtcMs = new DateTimeOffset(nextLocal).ToUnixTimeMilliseconds();

        var triggerIntent = new Intent(_context, typeof(AlarmReceiver));
        triggerIntent.SetAction(AlarmReceiver.ActionTriggerAlarm);
        triggerIntent.PutExtra(AlarmReceiver.ExtraAlarmLabel, string.IsNullOrWhiteSpace(label) ? "Snoozed Alarm" : $"{label} (Snoozed)");
        triggerIntent.PutExtra(AlarmReceiver.ExtraAlarmTime, nextLocal.ToString("HH:mm"));
        triggerIntent.PutExtra(AlarmReceiver.ExtraSoundUri, soundUri);
        triggerIntent.PutExtra(AlarmReceiver.ExtraVibrate, vibrate);

        var pending = PendingIntent.GetBroadcast(
            _context,
            9999,
            triggerIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

        var showIntent = PendingIntent.GetActivity(
            _context,
            0,
            new Intent(_context, typeof(MainActivity)),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        alarmManager.SetAlarmClock(new AlarmManager.AlarmClockInfo(triggerUtcMs, showIntent), pending);
        NotifyTileChanged();
    }

    public void NotifyTileChanged() => RequestTileRefresh(_context);

    public static void RequestTileRefresh(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(24))
        {
            return;
        }

        try
        {
            TileService.RequestListeningState(
                context,
                new ComponentName(context, Java.Lang.Class.FromType(typeof(AlarmTileService))));
        }
        catch
        {
            // Ignore if tile has not been added to Quick Settings yet.
        }
    }

    private static int GetRequestCode(Guid id) => id.GetHashCode() & 0x7FFFFFFF;
}
