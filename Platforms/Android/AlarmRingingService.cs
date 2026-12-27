using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using AndroidX.Core.App;

namespace FastAlarm.Platforms.Android;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public sealed class AlarmRingingService : Service
{
    public const string ChannelId = "fast_alarm_ringing_channel";
    public const int NotificationId = 9001;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        EnsureNotificationChannel();

        var label = intent?.GetStringExtra(AlarmReceiver.ExtraAlarmLabel);
        var time = intent?.GetStringExtra(AlarmReceiver.ExtraAlarmTime);
        var soundUri = intent?.GetStringExtra(AlarmReceiver.ExtraSoundUri);
        var vibrate = intent?.GetBooleanExtra(AlarmReceiver.ExtraVibrate, true) ?? true;

        var title = string.IsNullOrWhiteSpace(label) ? $"Alarm {time}".Trim() : $"{time} — {label}";

        var stopIntent = new Intent(this, typeof(AlarmReceiver));
        stopIntent.SetAction(AlarmReceiver.ActionStopAlarm);
        var stopPending = PendingIntent.GetBroadcast(
            this,
            1001,
            stopIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var snoozeIntent = new Intent(this, typeof(AlarmReceiver));
        snoozeIntent.SetAction(AlarmReceiver.ActionSnoozeAlarm);
        snoozeIntent.PutExtra(AlarmReceiver.ExtraAlarmLabel, label);
        snoozeIntent.PutExtra(AlarmReceiver.ExtraSoundUri, soundUri);
        snoozeIntent.PutExtra(AlarmReceiver.ExtraVibrate, vibrate);
        var snoozePending = PendingIntent.GetBroadcast(
            this,
            1003,
            snoozeIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var openIntent = new Intent(this, typeof(MainActivity));
        openIntent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        var openPending = PendingIntent.GetActivity(
            this,
            1002,
            openIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var expandedView = new RemoteViews(PackageName, Resource.Layout.notification_alarm_ringing);
        expandedView.SetTextViewText(Resource.Id.notif_title, title);
        expandedView.SetTextViewText(Resource.Id.notif_subtitle, "Ringing");
        expandedView.SetOnClickPendingIntent(Resource.Id.btn_notif_stop, stopPending);
        expandedView.SetOnClickPendingIntent(Resource.Id.btn_notif_snooze, snoozePending);

        var compactView = new RemoteViews(PackageName, Resource.Layout.notification_alarm_compact);
        compactView.SetTextViewText(Resource.Id.notif_compact_title, title);
        compactView.SetOnClickPendingIntent(Resource.Id.btn_compact_stop, stopPending);

        var notification = new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_fast_alarm)!
            .SetContentTitle(title)!
            .SetContentText("Tap Stop to silence immediately")!
            .SetCategory(NotificationCompat.CategoryAlarm)!
            .SetPriority(NotificationCompat.PriorityMax)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetOngoing(true)!
            .SetAutoCancel(false)!
            .SetContentIntent(openPending)!
            .SetFullScreenIntent(openPending, true)!
            .SetStyle(new NotificationCompat.DecoratedCustomViewStyle())!
            .SetCustomContentView(compactView)!
            .SetCustomBigContentView(expandedView)!
            .SetCustomHeadsUpContentView(expandedView)!
            .Build()!;

        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            StartForeground(NotificationId, notification, ForegroundService.TypeMediaPlayback);
        }
        else
        {
            StartForeground(NotificationId, notification);
        }

        AlarmAudioEngine.Start(this, soundUri, vibrate);

        return StartCommandResult.NotSticky;
    }

    public override void OnDestroy()
    {
        AlarmAudioEngine.StopImmediately();
        base.OnDestroy();
    }

    private void EnsureNotificationChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var manager = GetSystemService(NotificationService) as NotificationManager;
        if (manager is null || manager.GetNotificationChannel(ChannelId) is not null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, "Ringing Alarms", NotificationImportance.High)
        {
            Description = "High-priority alarm notifications with instant Stop and Snooze",
            LockscreenVisibility = NotificationVisibility.Public
        };
        // Silence channel sound so AlarmAudioEngine handles playback cleanly on the Alarm stream.
        channel.SetSound(null, null);
        manager.CreateNotificationChannel(channel);
    }
}
