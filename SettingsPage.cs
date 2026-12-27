using FastAlarm.Models;
using FastAlarm.Platforms.Android;
using FastAlarm.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FastAlarm;

public sealed class SettingsPage : ContentPage
{
    private readonly IAlarmSettingsStore _settingsStore;
    private readonly IAlarmStore _alarmStore;
    private readonly IAlarmScheduler _scheduler;
    private readonly ISoundPickerService _soundPicker;
    private readonly IQuickSettingsTileHelper _tileHelper;
    private readonly Action _onSettingsChanged;

    private readonly Label _defaultSoundLabel;
    private readonly Label _tileStatusLabel;
    private readonly Switch _defaultVibrateSwitch;
    private AlarmSettings _settings;

    public SettingsPage(
        IAlarmSettingsStore settingsStore,
        IAlarmStore alarmStore,
        IAlarmScheduler scheduler,
        ISoundPickerService soundPicker,
        IQuickSettingsTileHelper tileHelper,
        Action onSettingsChanged)
    {
        _settingsStore = settingsStore;
        _alarmStore = alarmStore;
        _scheduler = scheduler;
        _soundPicker = soundPicker;
        _tileHelper = tileHelper;
        _onSettingsChanged = onSettingsChanged;
        _settings = _settingsStore.Get();

        Title = "Alarm Defaults";
        BackgroundColor = Color.FromArgb("#111318");

        _defaultSoundLabel = new Label
        {
            Text = _settings.DefaultSoundName,
            TextColor = Color.FromArgb("#8AB4F8"),
            FontSize = 14
        };

        var pickMp3Btn = CreateButton("Choose Default MP3", "#8AB4F8", "#111318", OnPickDefaultMp3Clicked);
        var resetSoundBtn = CreateButton("Use System Default", "#282C34", "#E2E2E6", OnResetDefaultSoundClicked);

        _defaultVibrateSwitch = new Switch
        {
            IsToggled = _settings.DefaultVibrate,
            OnColor = Color.FromArgb("#8AB4F8"),
            VerticalOptions = LayoutOptions.Center
        };
        _defaultVibrateSwitch.Toggled += (_, e) =>
        {
            _settings.DefaultVibrate = e.Value;
            PersistAndReschedule();
        };

        var vibrateRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        vibrateRow.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                new Label { Text = "Vibrate by default", TextColor = Colors.White, FontSize = 15, FontAttributes = FontAttributes.Bold },
                new Label { Text = "Applied automatically when creating new alarms", TextColor = Color.FromArgb("#9AA0A6"), FontSize = 12 }
            }
        }, 0, 0);
        vibrateRow.Add(_defaultVibrateSwitch, 1, 0);

        _tileStatusLabel = new Label
        {
            Text = "Adds Fast Alarm directly to Pixel Quick Settings with zero persistent status-bar alarm icon. Then drag Google's stock 'Alarm' tile out once via Edit (pencil).",
            TextColor = Color.FromArgb("#9AA0A6"),
            FontSize = 12
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 14,
                Children =
                {
                    CreateCard(new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            new Label { Text = "Default Alarm Sound (MP3)", TextColor = Colors.White, FontSize = 16, FontAttributes = FontAttributes.Bold },
                            new Label { Text = "All new alarms (and alarms set to Default) will play this sound.", TextColor = Color.FromArgb("#9AA0A6"), FontSize = 12 },
                            _defaultSoundLabel,
                            new HorizontalStackLayout
                            {
                                Spacing = 10,
                                Children = { pickMp3Btn, resetSoundBtn }
                            }
                        }
                    }),
                    CreateCard(vibrateRow),
                    CreateCard(new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            new Label { Text = "Test Instant Stop", TextColor = Colors.White, FontSize = 16, FontAttributes = FontAttributes.Bold },
                            new Label { Text = "Ring immediately with your default MP3 to test the 0ms Stop button in the notification shade.", TextColor = Color.FromArgb("#9AA0A6"), FontSize = 12 },
                            new HorizontalStackLayout
                            {
                                Spacing = 10,
                                Children =
                                {
                                    CreateButton("Test Ring", "#282C34", "#8AB4F8", OnTestRingClicked),
                                    CreateButton("Stop Now", "#B3261E", "#FFFFFF", OnStopNowClicked)
                                }
                            }
                        }
                    }),
                    CreateCard(new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            new Label { Text = "Pixel Quick Settings Tile", TextColor = Colors.White, FontSize = 16, FontAttributes = FontAttributes.Bold },
                            _tileStatusLabel,
                            CreateButton("Add Fast Alarm to Quick Settings", "#8AB4F8", "#111318", OnAddQuickSettingsTileClicked)
                        }
                    })
                }
            }
        };
    }

    private async void OnPickDefaultMp3Clicked(object? sender, EventArgs e)
    {
        var picked = await _soundPicker.PickCustomMp3Async();
        if (picked is null)
        {
            return;
        }

        _settings.DefaultSoundUri = picked.Value.Uri;
        _settings.DefaultSoundName = picked.Value.DisplayName;
        _defaultSoundLabel.Text = _settings.DefaultSoundName;
        PersistAndReschedule();
    }

    private void OnResetDefaultSoundClicked(object? sender, EventArgs e)
    {
        _settings.DefaultSoundUri = null;
        _settings.DefaultSoundName = "System Default";
        _defaultSoundLabel.Text = _settings.DefaultSoundName;
        PersistAndReschedule();
    }

    private void PersistAndReschedule()
    {
        _settingsStore.Save(_settings);
        _scheduler.RescheduleAll(_alarmStore.GetAll());
        _onSettingsChanged();
    }

    private async void OnAddQuickSettingsTileClicked(object? sender, EventArgs e)
    {
        var result = await _tileHelper.RequestAddTileAsync();
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _tileStatusLabel.Text = result;
            _tileStatusLabel.TextColor = Color.FromArgb("#8AB4F8");
        });
    }

    private void OnTestRingClicked(object? sender, EventArgs e)
    {
        var context = global::Android.App.Application.Context;
        var serviceIntent = new global::Android.Content.Intent(context, typeof(AlarmRingingService));
        serviceIntent.PutExtra(AlarmReceiver.ExtraAlarmLabel, "Test Alarm");
        serviceIntent.PutExtra(AlarmReceiver.ExtraAlarmTime, DateTime.Now.ToString("HH:mm"));
        serviceIntent.PutExtra(AlarmReceiver.ExtraSoundUri, _settings.DefaultSoundUri);
        serviceIntent.PutExtra(AlarmReceiver.ExtraVibrate, _settings.DefaultVibrate);

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            context.StartForegroundService(serviceIntent);
        }
        else
        {
            context.StartService(serviceIntent);
        }
    }

    private void OnStopNowClicked(object? sender, EventArgs e)
    {
        var context = global::Android.App.Application.Context;
        var stopIntent = new global::Android.Content.Intent(context, typeof(AlarmReceiver));
        stopIntent.SetAction(AlarmReceiver.ActionStopAlarm);
        context.SendBroadcast(stopIntent);
    }

    private static Border CreateCard(View content) => new()
    {
        BackgroundColor = Color.FromArgb("#1C1F26"),
        Stroke = Color.FromArgb("#2C303A"),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 16 },
        Padding = 16,
        Content = content
    };

    private static Button CreateButton(string text, string bgHex, string fgHex, EventHandler clicked)
    {
        var btn = new Button
        {
            Text = text,
            BackgroundColor = Color.FromArgb(bgHex),
            TextColor = Color.FromArgb(fgHex),
            FontSize = 13,
            Padding = new Thickness(14, 10),
            CornerRadius = 10
        };
        btn.Clicked += clicked;
        return btn;
    }
}
