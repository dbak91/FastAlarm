using Android.App;
using Android.Content;
using Android.Graphics.Drawables;
using FastAlarm.Services;
using Java.Util.Functions;

namespace FastAlarm.Platforms.Android;

public sealed class AndroidQuickSettingsTileHelper : IQuickSettingsTileHelper
{
    public Task<string> RequestAddTileAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return Task.FromResult("Swipe down twice → tap Edit (pencil) → drag 'Fast Alarm' into Quick Settings.");
        }

        var context = global::Android.App.Application.Context;
        var sbm = context.GetSystemService(Context.StatusBarService) as StatusBarManager;
        if (sbm is null || context.MainExecutor is null)
        {
            return Task.FromResult("Quick Settings manager unavailable — add 'Fast Alarm' manually via Quick Settings → Edit.");
        }

        var tcs = new TaskCompletionSource<string>();
        var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(AlarmTileService)));
        var icon = Icon.CreateWithResource(context, Resource.Drawable.ic_fast_alarm);

        sbm.RequestAddTileService(
            component,
            "Fast Alarm",
            icon,
            context.MainExecutor,
            new ResultConsumer(code =>
            {
                var message = code switch
                {
                    2 => "Added! Now drag Google's stock 'Alarm' tile out via Quick Settings → Edit so only Fast Alarm remains.",
                    1 => "Fast Alarm is already in your Quick Settings! Drag Google's stock 'Alarm' tile out via Quick Settings → Edit.",
                    _ => "Not added — you can try again or add 'Fast Alarm' manually via Quick Settings → Edit."
                };
                tcs.TrySetResult(message);
            }));

        return tcs.Task;
    }

    private sealed class ResultConsumer(Action<int> onResult) : Java.Lang.Object, IConsumer
    {
        public void Accept(Java.Lang.Object? value)
        {
            int code = value is Java.Lang.Integer ji ? ji.IntValue() : -1;
            onResult(code);
        }
    }
}
