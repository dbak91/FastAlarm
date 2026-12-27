using Android.Text.Format;
using FastAlarm.Services;
using FastAlarm.Views;

namespace FastAlarm.Platforms.Android;

/// <summary>
/// Opens our custom dark Material You clock modal with 0ms instant snap from Hour to Minute.
/// Respects the Pixel's 24-hour vs 12-hour system setting.
/// </summary>
public sealed class AndroidTimePickerService : ITimePickerService
{
    public async Task<(int Hour, int Minute)?> PickTimeAsync(int initialHour, int initialMinute)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page is null)
        {
            return null;
        }

        bool is24Hour = DateFormat.Is24HourFormat(global::Android.App.Application.Context);
        var modal = new ClockTimePickerModal(initialHour, initialMinute, is24Hour);

        await page.Navigation.PushModalAsync(modal, animated: false);
        return await modal.ResultTask;
    }
}
