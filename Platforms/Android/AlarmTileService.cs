using Android.App;
using Android.Content;
using Android.Graphics.Drawables;
using Android.Service.QuickSettings;
using FastAlarm.Services;

namespace FastAlarm.Platforms.Android;

/// <summary>
/// Pixel Quick Settings tile.
/// Shows the next scheduled alarm in the top dropdown; tapping stops a ringing alarm immediately
/// or opens Fast Alarm directly.
/// </summary>
[Service(
    Name = "uk.co.dbak91.fastalarm.AlarmTileService",
    Exported = true,
    Label = "Fast Alarm",
    Icon = "@drawable/ic_fast_alarm",
    Permission = global::Android.Manifest.Permission.BindQuickSettingsTile)]
[IntentFilter([ActionQsTile])]
public sealed class AlarmTileService : TileService
{
    public override void OnStartListening()
    {
        base.OnStartListening();
        RefreshTile();
    }

    public override void OnClick()
    {
        base.OnClick();

        if (AlarmAudioEngine.IsRinging)
        {
            var stopIntent = new Intent(this, typeof(AlarmReceiver));
            stopIntent.SetAction(AlarmReceiver.ActionStopAlarm);
            SendBroadcast(stopIntent);
            RefreshTile();
            return;
        }

        var launchIntent = new Intent(this, typeof(MainActivity));
        launchIntent.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);

        if (OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            var pending = PendingIntent.GetActivity(
                this,
                0,
                launchIntent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            StartActivityAndCollapse(pending!);
        }
        else
        {
#pragma warning disable CA1422
            StartActivityAndCollapse(launchIntent);
#pragma warning restore CA1422
        }
    }

    private void RefreshTile()
    {
        var tile = QsTile;
        if (tile is null)
        {
            return;
        }

        var store = new JsonAlarmStore();
        var enabled = store.GetAll().Where(a => a.IsEnabled).ToList();

        if (AlarmAudioEngine.IsRinging)
        {
            tile.State = TileState.Active;
            tile.Label = "Stop Alarm";
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                tile.Subtitle = "Ringing — tap to stop";
            }
        }
        else if (enabled.Count > 0)
        {
            var now = DateTime.Now;
            var next = enabled
                .Select(a => new { Alarm = a, Trigger = AlarmTimeCalculator.GetNextTriggerLocal(a, now) })
                .OrderBy(x => x.Trigger)
                .First();

            tile.State = TileState.Active;
            tile.Label = "Fast Alarm";
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                tile.Subtitle = $"Next: {next.Trigger:ddd HH:mm}";
            }
        }
        else
        {
            tile.State = TileState.Inactive;
            tile.Label = "Fast Alarm";
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                tile.Subtitle = "No alarms set";
            }
        }

        tile.Icon = Icon.CreateWithResource(this, Resource.Drawable.ic_fast_alarm);
        tile.UpdateTile();
    }
}
