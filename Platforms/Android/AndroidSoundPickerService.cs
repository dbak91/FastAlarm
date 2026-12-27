using Android.App;
using Android.Content;
using Android.Provider;
using FastAlarm.Services;
using AndroidUri = Android.Net.Uri;

namespace FastAlarm.Platforms.Android;

public sealed class AndroidSoundPickerService : ISoundPickerService
{
    public const int RequestCodePickAudio = 4242;
    private static TaskCompletionSource<(string Uri, string DisplayName)?>? _pendingPick;

    public Task<(string Uri, string DisplayName)?> PickCustomMp3Async()
    {
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null)
        {
            return Task.FromResult<(string Uri, string DisplayName)?>(null);
        }

        _pendingPick?.TrySetResult(null);
        _pendingPick = new TaskCompletionSource<(string Uri, string DisplayName)?>();

        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("audio/*");
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantPersistableUriPermission);

        activity.StartActivityForResult(intent, RequestCodePickAudio);
        return _pendingPick.Task;
    }

    public static void HandleActivityResult(Activity activity, int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != RequestCodePickAudio || _pendingPick is null)
        {
            return;
        }

        var tcs = _pendingPick;
        _pendingPick = null;

        if (resultCode != Result.Ok || data?.Data is not { } uri)
        {
            tcs.TrySetResult(null);
            return;
        }

        try
        {
            activity.ContentResolver?.TakePersistableUriPermission(
                uri,
                ActivityFlags.GrantReadUriPermission);
        }
        catch
        {
            // Some providers do not support persistable permissions; still return the URI.
        }

        var name = QueryDisplayName(activity, uri) ?? "Custom MP3";
        tcs.TrySetResult((uri.ToString()!, name));
    }

    private static string? QueryDisplayName(Context context, AndroidUri uri)
    {
        using var cursor = context.ContentResolver?.Query(
            uri,
            [IOpenableColumns.DisplayName],
            null,
            null,
            null);

        if (cursor is not null && cursor.MoveToFirst())
        {
            int idx = cursor.GetColumnIndex(IOpenableColumns.DisplayName);
            if (idx >= 0)
            {
                return cursor.GetString(idx);
            }
        }

        return uri.LastPathSegment;
    }
}
