using Android.Content;
using Android.Media;
using Android.OS;
using AndroidApp = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace FastAlarm.Platforms.Android;

/// <summary>
/// Thread-safe singleton audio &amp; vibration engine for ringing alarms.
/// Issue A fix: StopImmediately() synchronously stops and releases MediaPlayer
/// and Vibrator in ~0ms without waiting for service teardown or fade-out.
/// </summary>
public static class AlarmAudioEngine
{
    private static readonly object Gate = new();
    private static MediaPlayer? _player;
    private static Vibrator? _vibrator;
    private static PowerManager.WakeLock? _wakeLock;

    public static bool IsRinging { get; private set; }
    public static event Action? RingingStateChanged;

    public static void Start(Context context, string? soundUri, bool vibrate)
    {
        lock (Gate)
        {
            StopLocked();

            AcquireWakeLock(context);

            var audioUri = ResolveAlarmUri(soundUri);
            var player = new MediaPlayer();
            player.SetAudioAttributes(new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Alarm)!
                .SetContentType(AudioContentType.Music)!
                .Build());

            try
            {
                player.SetDataSource(context, audioUri);
            }
            catch
            {
                // Fall back to system default alarm ringtone if custom MP3 URI is unavailable.
                var fallback = RingtoneManager.GetDefaultUri(RingtoneType.Alarm)
                    ?? RingtoneManager.GetDefaultUri(RingtoneType.Notification);
                if (fallback is not null)
                {
                    player.Reset();
                    player.SetAudioAttributes(new AudioAttributes.Builder()
                        .SetUsage(AudioUsageKind.Alarm)!
                        .SetContentType(AudioContentType.Music)!
                        .Build());
                    player.SetDataSource(context, fallback);
                }
            }

            player.Looping = true;
            player.Prepare();
            player.Start();
            _player = player;

            if (vibrate)
            {
                StartVibration(context);
            }

            IsRinging = true;
        }

        RingingStateChanged?.Invoke();
    }

    public static void StopImmediately()
    {
        lock (Gate)
        {
            StopLocked();
        }

        RingingStateChanged?.Invoke();
    }

    private static void StopLocked()
    {
        IsRinging = false;

        if (_player is not null)
        {
            try
            {
                if (_player.IsPlaying)
                {
                    _player.Stop();
                }
            }
            catch
            {
                // Ignore state errors during emergency stop.
            }
            finally
            {
                _player.Release();
                _player.Dispose();
                _player = null;
            }
        }

        if (_vibrator is not null)
        {
            try
            {
                _vibrator.Cancel();
            }
            catch
            {
                // Ignore.
            }
            finally
            {
                _vibrator = null;
            }
        }

        if (_wakeLock is not null)
        {
            try
            {
                if (_wakeLock.IsHeld)
                {
                    _wakeLock.Release();
                }
            }
            catch
            {
                // Ignore.
            }
            finally
            {
                _wakeLock.Dispose();
                _wakeLock = null;
            }
        }
    }

    private static AndroidUri ResolveAlarmUri(string? soundUri)
    {
        if (!string.IsNullOrWhiteSpace(soundUri))
        {
            return AndroidUri.Parse(soundUri)!;
        }

        return RingtoneManager.GetDefaultUri(RingtoneType.Alarm)
            ?? RingtoneManager.GetDefaultUri(RingtoneType.Notification)!;
    }

    private static void StartVibration(Context context)
    {
        Vibrator? vibrator = null;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            var manager = context.GetSystemService(Context.VibratorManagerService) as VibratorManager;
            vibrator = manager?.DefaultVibrator;
        }
        else
        {
            vibrator = context.GetSystemService(Context.VibratorService) as Vibrator;
        }

        if (vibrator is null || !vibrator.HasVibrator)
        {
            return;
        }

        _vibrator = vibrator;
        long[] pattern = [0, 500, 350, 500, 350];

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            vibrator.Vibrate(VibrationEffect.CreateWaveform(pattern, 0));
        }
        else
        {
#pragma warning disable CA1422
            vibrator.Vibrate(pattern, 0);
#pragma warning restore CA1422
        }
    }

    private static void AcquireWakeLock(Context context)
    {
        var pm = context.GetSystemService(Context.PowerService) as PowerManager;
        if (pm is null)
        {
            return;
        }

        _wakeLock = pm.NewWakeLock(WakeLockFlags.Partial, "FastAlarm::AlarmWakeLock");
        _wakeLock?.Acquire(10 * 60 * 1000L);
    }
}
