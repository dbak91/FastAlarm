using Android.App;
using Android.Content;
using FastAlarm.Services;

namespace FastAlarm.Platforms.Android;

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted])]
public sealed class AlarmReceiver : BroadcastReceiver
{
    public const string ActionTriggerAlarm = "uk.co.dbak91.fastalarm.ACTION_TRIGGER_ALARM";
    public const string ActionStopAlarm = "uk.co.dbak91.fastalarm.ACTION_STOP_ALARM";
    public const string ActionSnoozeAlarm = "uk.co.dbak91.fastalarm.ACTION_SNOOZE_ALARM";

    public const string ExtraAlarmId = "alarm_id";
    public const string ExtraAlarmLabel = "alarm_label";
    public const string ExtraAlarmTime = "alarm_time";
    public const string ExtraSoundUri = "sound_uri";
    public const string ExtraVibrate = "vibrate";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
        {
            return;
        }

        if (intent.Action == ActionStopAlarm)
        {
            // Issue A fix: kill audio & vibration synchronously BEFORE tearing down the service/notification.
            AlarmAudioEngine.StopImmediately();

            var nm = context.GetSystemService(Context.NotificationService) as NotificationManager;
            nm?.Cancel(AlarmRingingService.NotificationId);

            context.StopService(new Intent(context, typeof(AlarmRingingService)));
            AndroidAlarmScheduler.RequestTileRefresh(context);
            return;
        }

        if (intent.Action == ActionSnoozeAlarm)
        {
            AlarmAudioEngine.StopImmediately();

            var nm = context.GetSystemService(Context.NotificationService) as NotificationManager;
            nm?.Cancel(AlarmRingingService.NotificationId);

            context.StopService(new Intent(context, typeof(AlarmRingingService)));

            var label = intent.GetStringExtra(ExtraAlarmLabel);
            var soundUri = intent.GetStringExtra(ExtraSoundUri);
            var vibrate = intent.GetBooleanExtra(ExtraVibrate, true);
            new AndroidAlarmScheduler(context).ScheduleSnooze(label, soundUri, vibrate, snoozeMinutes: 9);
            return;
        }

        if (intent.Action == Intent.ActionBootCompleted)
        {
            var store = new JsonAlarmStore();
            var scheduler = new AndroidAlarmScheduler(context);
            scheduler.RescheduleAll(store.GetAll());
            return;
        }

        if (intent.Action == ActionTriggerAlarm)
        {
            string? resolvedSoundUri = intent.GetStringExtra(ExtraSoundUri);
            var alarmIdStr = intent.GetStringExtra(ExtraAlarmId);
            if (Guid.TryParse(alarmIdStr, out var alarmId))
            {
                var store = new JsonAlarmStore();
                var alarm = store.GetById(alarmId);
                if (alarm is not null)
                {
                    var settings = new JsonAlarmSettingsStore().Get();
                    resolvedSoundUri = alarm.SoundUri ?? settings.DefaultSoundUri;

                    if (alarm.RepeatDays == Models.AlarmDays.None)
                    {
                        alarm.IsEnabled = false;
                        store.Update(alarm);
                    }
                    else
                    {
                        new AndroidAlarmScheduler(context).Schedule(alarm);
                    }
                }
            }

            var serviceIntent = new Intent(context, typeof(AlarmRingingService));
            serviceIntent.PutExtra(ExtraAlarmLabel, intent.GetStringExtra(ExtraAlarmLabel) ?? "Alarm");
            serviceIntent.PutExtra(ExtraAlarmTime, intent.GetStringExtra(ExtraAlarmTime) ?? string.Empty);
            serviceIntent.PutExtra(ExtraSoundUri, resolvedSoundUri);
            serviceIntent.PutExtra(ExtraVibrate, intent.GetBooleanExtra(ExtraVibrate, true));

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                context.StartForegroundService(serviceIntent);
            }
            else
            {
                context.StartService(serviceIntent);
            }
        }
    }
}
