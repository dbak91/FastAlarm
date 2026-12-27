using FastAlarm.Platforms.Android;
using FastAlarm.Services;

namespace FastAlarm;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<IAlarmStore, JsonAlarmStore>();
        builder.Services.AddSingleton<IAlarmSettingsStore, JsonAlarmSettingsStore>();
        builder.Services.AddSingleton<IAlarmScheduler, AndroidAlarmScheduler>();
        builder.Services.AddSingleton<ISoundPickerService, AndroidSoundPickerService>();
        builder.Services.AddSingleton<ITimePickerService, AndroidTimePickerService>();
        builder.Services.AddSingleton<IQuickSettingsTileHelper, AndroidQuickSettingsTileHelper>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
