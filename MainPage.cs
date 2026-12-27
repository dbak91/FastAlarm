using FastAlarm.Models;
using FastAlarm.Platforms.Android;
using FastAlarm.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FastAlarm;

public class MainPage : ContentPage
{
    private readonly IAlarmStore _store;
    private readonly IAlarmSettingsStore _settingsStore;
    private readonly IAlarmScheduler _scheduler;
    private readonly ISoundPickerService _soundPicker;
    private readonly ITimePickerService _timePickerService;
    private readonly IQuickSettingsTileHelper _tileHelper;

    private readonly VerticalStackLayout _alarmListStack;
    private readonly Border _ringingBanner;
    private readonly Border _statusBanner;
    private readonly Label _statusLabel;
    private readonly HorizontalStackLayout _bulkActionsBar;
    private readonly Button _deleteSelectedButton;
    private readonly ToolbarItem _selectToolbarItem;

    private readonly HashSet<Guid> _selectedIds = [];
    private Guid? _expandedAlarmId;
    private bool _isSelectMode;
    private CancellationTokenSource? _statusDismissCts;

    public MainPage(
        IAlarmStore store,
        IAlarmSettingsStore settingsStore,
        IAlarmScheduler scheduler,
        ISoundPickerService soundPicker,
        ITimePickerService timePickerService,
        IQuickSettingsTileHelper tileHelper)
    {
        _store = store;
        _settingsStore = settingsStore;
        _scheduler = scheduler;
        _soundPicker = soundPicker;
        _timePickerService = timePickerService;
        _tileHelper = tileHelper;

        Title = "Alarm";
        BackgroundColor = Color.FromArgb("#111318");

        _selectToolbarItem = new ToolbarItem { Text = "Select" };
        _selectToolbarItem.Clicked += OnToggleSelectModeClicked;
        ToolbarItems.Add(_selectToolbarItem);

        var settingsToolbarItem = new ToolbarItem { Text = "Defaults" };
        settingsToolbarItem.Clicked += OnOpenSettingsClicked;
        ToolbarItems.Add(settingsToolbarItem);

        var ringingGrid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        ringingGrid.Add(new Label
        {
            Text = "ALARM RINGING",
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 16,
            VerticalOptions = LayoutOptions.Center
        }, 0, 0);
        ringingGrid.Add(CreatePillButton("STOP", "#FFFFFF", "#B3261E", OnStopRingingClicked), 1, 0);

        _ringingBanner = new Border
        {
            IsVisible = AlarmAudioEngine.IsRinging,
            BackgroundColor = Color.FromArgb("#B3261E"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Margin = new Thickness(16, 12, 16, 0),
            Padding = 14,
            Content = ringingGrid
        };

        _deleteSelectedButton = CreatePillButton("Delete (0)", "#B3261E", "#FFFFFF", OnDeleteSelectedClicked);
        _bulkActionsBar = new HorizontalStackLayout
        {
            IsVisible = false,
            Spacing = 8,
            Margin = new Thickness(16, 10, 16, 0),
            Children =
            {
                CreatePillButton("Select All", "#282C34", "#FFFFFF", OnSelectAllClicked),
                _deleteSelectedButton,
                CreatePillButton("Delete All", "#5C1D1B", "#FFFFFF", OnDeleteAllClicked)
            }
        };

        _statusLabel = new Label
        {
            TextColor = Color.FromArgb("#D3E3FD"),
            FontSize = 13
        };
        _statusBanner = new Border
        {
            IsVisible = false,
            BackgroundColor = Color.FromArgb("#1F2A3C"),
            Stroke = Color.FromArgb("#3A4D6B"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Margin = new Thickness(16, 10, 16, 0),
            Padding = new Thickness(14, 10),
            Content = _statusLabel
        };

        _alarmListStack = new VerticalStackLayout
        {
            Padding = new Thickness(16, 12, 16, 104),
            Spacing = 12
        };

        var scrollView = new ScrollView { Content = _alarmListStack };

        var mainGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        mainGrid.Add(_ringingBanner, 0, 0);
        mainGrid.Add(_bulkActionsBar, 0, 1);
        mainGrid.Add(_statusBanner, 0, 2);
        mainGrid.Add(scrollView, 0, 3);

        var fab = new Button
        {
            Text = "+",
            FontSize = 30,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#041E49"),
            BackgroundColor = Color.FromArgb("#A8C7FA"),
            WidthRequest = 64,
            HeightRequest = 64,
            CornerRadius = 32,
            Padding = 0,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, 22, 26),
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 4),
                Radius = 10,
                Opacity = 0.45f
            }
        };
        fab.Clicked += OnAddAlarmFabClicked;

        var root = new Grid();
        root.Add(mainGrid);
        root.Add(fab);

        Content = root;

        AlarmAudioEngine.RingingStateChanged += OnRingingStateChanged;
        RenderAlarms();
    }

    private void RenderAlarms()
    {
        _alarmListStack.Children.Clear();
        var alarms = _store.GetAll();
        var defaults = _settingsStore.Get();

        if (alarms.Count == 0)
        {
            _alarmListStack.Children.Add(new VerticalStackLayout
            {
                Padding = new Thickness(24, 96, 24, 24),
                Spacing = 8,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label
                    {
                        Text = "No alarms",
                        TextColor = Color.FromArgb("#E2E2E6"),
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment = TextAlignment.Center
                    },
                    new Label
                    {
                        Text = $"Tap + to set an alarm.\nDefault sound: {defaults.DefaultSoundName}",
                        TextColor = Color.FromArgb("#9AA0A6"),
                        FontSize = 14,
                        HorizontalTextAlignment = TextAlignment.Center
                    }
                }
            });
            UpdateBulkDeleteCount();
            return;
        }

        foreach (var alarm in alarms)
        {
            _alarmListStack.Children.Add(BuildAlarmCard(alarm, defaults));
        }

        UpdateBulkDeleteCount();
    }

    private View BuildAlarmCard(AlarmItem alarm, AlarmSettings defaults)
    {
        bool isExpanded = _expandedAlarmId == alarm.Id;
        bool isCustomSound = !string.IsNullOrWhiteSpace(alarm.SoundUri);
        string effectiveSoundLabel = isCustomSound
            ? alarm.SoundName
            : $"Default ({defaults.DefaultSoundName})";

        var topGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        if (_isSelectMode)
        {
            var cb = new CheckBox
            {
                IsChecked = _selectedIds.Contains(alarm.Id),
                Color = Color.FromArgb("#A8C7FA"),
                VerticalOptions = LayoutOptions.Center
            };
            cb.CheckedChanged += (_, e) =>
            {
                if (e.Value) _selectedIds.Add(alarm.Id);
                else _selectedIds.Remove(alarm.Id);
                UpdateBulkDeleteCount();
            };
            topGrid.Add(cb, 0, 0);
        }

        var timeLabel = new Label
        {
            Text = alarm.TimeDisplay,
            FontSize = 38,
            FontAttributes = FontAttributes.Bold,
            TextColor = alarm.IsEnabled ? Colors.White : Color.FromArgb("#8E9199")
        };
        var timeTap = new TapGestureRecognizer();
        timeTap.Tapped += async (_, _) => await EditAlarmTimeAsync(alarm);
        timeLabel.GestureRecognizers.Add(timeTap);

        var summaryText = string.IsNullOrWhiteSpace(alarm.Label)
            ? alarm.RepeatDisplay
            : $"{alarm.Label} • {alarm.RepeatDisplay}";

        var summaryLabel = new Label
        {
            Text = summaryText,
            FontSize = 13,
            TextColor = alarm.IsEnabled ? Color.FromArgb("#C4C7D0") : Color.FromArgb("#74777F")
        };

        var leftStack = new VerticalStackLayout
        {
            Spacing = 2,
            Children = { timeLabel, summaryLabel }
        };

        var toggle = new Switch
        {
            IsToggled = alarm.IsEnabled,
            OnColor = Color.FromArgb("#A8C7FA"),
            VerticalOptions = LayoutOptions.Center
        };
        toggle.Toggled += (_, e) =>
        {
            alarm.IsEnabled = e.Value;
            _store.Update(alarm);
            if (e.Value) _scheduler.Schedule(alarm);
            else _scheduler.Cancel(alarm.Id);
            RenderAlarms();
        };

        var chevron = new Label
        {
            Text = isExpanded ? "▴" : "▾",
            FontSize = 18,
            TextColor = Color.FromArgb("#9AA0A6"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            WidthRequest = 32,
            HeightRequest = 32
        };

        var rightStack = new HorizontalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center,
            Children = { toggle, chevron }
        };

        topGrid.Add(leftStack, 1, 0);
        topGrid.Add(rightStack, 2, 0);

        var expandTap = new TapGestureRecognizer();
        expandTap.Tapped += (_, _) =>
        {
            _expandedAlarmId = isExpanded ? null : alarm.Id;
            RenderAlarms();
        };
        chevron.GestureRecognizers.Add(expandTap);
        summaryLabel.GestureRecognizers.Add(expandTap);

        var cardStack = new VerticalStackLayout { Spacing = 12 };
        cardStack.Children.Add(topGrid);

        if (isExpanded)
        {
            cardStack.Children.Add(new BoxView
            {
                HeightRequest = 1,
                BackgroundColor = Color.FromArgb("#2C303A")
            });

            // Day-of-week chips (stock Google Clock style)
            var dayRow = new HorizontalStackLayout { Spacing = 6 };
            foreach (var (day, shortName) in new[]
            {
                (AlarmDays.Monday, "M"),
                (AlarmDays.Tuesday, "T"),
                (AlarmDays.Wednesday, "W"),
                (AlarmDays.Thursday, "T"),
                (AlarmDays.Friday, "F"),
                (AlarmDays.Saturday, "S"),
                (AlarmDays.Sunday, "S")
            })
            {
                bool active = alarm.RepeatDays.HasFlag(day);
                var dayBtn = new Button
                {
                    Text = shortName,
                    WidthRequest = 36,
                    HeightRequest = 36,
                    Padding = 0,
                    CornerRadius = 18,
                    FontSize = 12,
                    BackgroundColor = active ? Color.FromArgb("#A8C7FA") : Color.FromArgb("#282C34"),
                    TextColor = active ? Color.FromArgb("#041E49") : Colors.White
                };
                dayBtn.Clicked += (_, _) =>
                {
                    alarm.RepeatDays ^= day;
                    _store.Update(alarm);
                    if (alarm.IsEnabled) _scheduler.Schedule(alarm);
                    RenderAlarms();
                };
                dayRow.Children.Add(dayBtn);
            }
            cardStack.Children.Add(dayRow);

            // Label editor
            var labelEntry = new Entry
            {
                Text = alarm.Label,
                Placeholder = "Add label",
                PlaceholderColor = Color.FromArgb("#8E9199"),
                TextColor = Colors.White,
                BackgroundColor = Color.FromArgb("#14171D")
            };
            labelEntry.Completed += (_, _) => SaveLabel(alarm, labelEntry.Text);
            labelEntry.Unfocused += (_, _) => SaveLabel(alarm, labelEntry.Text);
            cardStack.Children.Add(labelEntry);

            // Per-alarm Sound (or inherit global default MP3)
            var soundRow = new Grid
            {
                ColumnSpacing = 8,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            soundRow.Add(new Label
            {
                Text = $"♪  {effectiveSoundLabel}",
                TextColor = Color.FromArgb("#E2E2E6"),
                FontSize = 13,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            }, 0, 0);
            soundRow.Add(CreatePillButton("Change MP3", "#282C34", "#A8C7FA", async (_, _) =>
            {
                var picked = await _soundPicker.PickCustomMp3Async();
                if (picked is null) return;
                alarm.SoundUri = picked.Value.Uri;
                alarm.SoundName = picked.Value.DisplayName;
                _store.Update(alarm);
                if (alarm.IsEnabled) _scheduler.Schedule(alarm);
                RenderAlarms();
            }), 1, 0);
            if (isCustomSound)
            {
                soundRow.Add(CreatePillButton("Default", "#282C34", "#C4C7D0", (_, _) =>
                {
                    alarm.SoundUri = null;
                    alarm.SoundName = "Default";
                    _store.Update(alarm);
                    if (alarm.IsEnabled) _scheduler.Schedule(alarm);
                    RenderAlarms();
                }), 2, 0);
            }
            cardStack.Children.Add(soundRow);

            // Vibrate + Delete row
            var bottomRow = new Grid
            {
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            var vibCheck = new CheckBox
            {
                IsChecked = alarm.Vibrate,
                Color = Color.FromArgb("#A8C7FA"),
                VerticalOptions = LayoutOptions.Center
            };
            vibCheck.CheckedChanged += (_, e) =>
            {
                alarm.Vibrate = e.Value;
                _store.Update(alarm);
                if (alarm.IsEnabled) _scheduler.Schedule(alarm);
            };
            bottomRow.Add(vibCheck, 0, 0);
            bottomRow.Add(new Label
            {
                Text = "Vibrate",
                TextColor = Color.FromArgb("#E2E2E6"),
                FontSize = 14,
                VerticalOptions = LayoutOptions.Center
            }, 1, 0);
            bottomRow.Add(CreatePillButton("Delete", "#3B1E1E", "#FFB4AB", (_, _) =>
            {
                _scheduler.Cancel(alarm.Id);
                _store.DeleteMany([alarm.Id]);
                _expandedAlarmId = null;
                HideStatus();
                RenderAlarms();
            }), 2, 0);

            cardStack.Children.Add(bottomRow);
        }

        return new Border
        {
            BackgroundColor = Color.FromArgb("#1C1F26"),
            Stroke = isExpanded ? Color.FromArgb("#A8C7FA") : Color.FromArgb("#2C303A"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(18, 16),
            Content = cardStack
        };
    }

    private async void OnAddAlarmFabClicked(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var picked = await _timePickerService.PickTimeAsync(now.Hour, now.Minute);
        if (picked is null)
        {
            return;
        }

        var defaults = _settingsStore.Get();
        var candidate = new AlarmItem
        {
            Hour = picked.Value.Hour,
            Minute = picked.Value.Minute,
            Label = string.Empty,
            RepeatDays = AlarmDays.None,
            SoundUri = null, // Inherit global default MP3
            SoundName = defaults.DefaultSoundName,
            Vibrate = defaults.DefaultVibrate,
            IsEnabled = true
        };

        var result = _store.AddOrUpdateDeduplicated(candidate);
        _scheduler.Schedule(result.Alarm);
        _expandedAlarmId = result.Alarm.Id;
        RenderAlarms();

        ShowStatus(result.Deduplicated
            ? $"Re-enabled existing {result.Alarm.TimeDisplay} alarm instead of creating a duplicate."
            : $"Alarm set for {result.Alarm.TimeDisplay} ({defaults.DefaultSoundName}).");
    }

    private async Task EditAlarmTimeAsync(AlarmItem alarm)
    {
        var picked = await _timePickerService.PickTimeAsync(alarm.Hour, alarm.Minute);
        if (picked is null)
        {
            return;
        }

        alarm.Hour = picked.Value.Hour;
        alarm.Minute = picked.Value.Minute;
        alarm.IsEnabled = true;
        _store.Update(alarm);
        _scheduler.Schedule(alarm);
        HideStatus();
        RenderAlarms();
    }

    private void SaveLabel(AlarmItem alarm, string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (alarm.Label == trimmed) return;
        alarm.Label = trimmed;
        _store.Update(alarm);
        if (alarm.IsEnabled) _scheduler.Schedule(alarm);
    }

    private async void OnOpenSettingsClicked(object? sender, EventArgs e)
    {
        var page = new SettingsPage(
            _settingsStore,
            _store,
            _scheduler,
            _soundPicker,
            _tileHelper,
            () => MainThread.BeginInvokeOnMainThread(RenderAlarms));
        await Navigation.PushAsync(page);
    }

    private void OnToggleSelectModeClicked(object? sender, EventArgs e)
    {
        _isSelectMode = !_isSelectMode;
        _selectedIds.Clear();
        _selectToolbarItem.Text = _isSelectMode ? "Done" : "Select";
        _bulkActionsBar.IsVisible = _isSelectMode;
        RenderAlarms();
    }

    private void OnSelectAllClicked(object? sender, EventArgs e)
    {
        var all = _store.GetAll();
        if (_selectedIds.Count == all.Count)
        {
            _selectedIds.Clear();
        }
        else
        {
            foreach (var alarm in all)
            {
                _selectedIds.Add(alarm.Id);
            }
        }
        RenderAlarms();
    }

    private void OnDeleteSelectedClicked(object? sender, EventArgs e)
    {
        if (_selectedIds.Count == 0) return;

        foreach (var id in _selectedIds)
        {
            _scheduler.Cancel(id);
        }

        int removed = _store.DeleteMany(_selectedIds);
        _selectedIds.Clear();
        _isSelectMode = false;
        _selectToolbarItem.Text = "Select";
        _bulkActionsBar.IsVisible = false;
        ShowStatus($"Deleted {removed} alarm(s).");
        RenderAlarms();
    }

    private async void OnDeleteAllClicked(object? sender, EventArgs e)
    {
        var all = _store.GetAll();
        if (all.Count == 0) return;

        bool confirm = await DisplayAlertAsync("Delete All Alarms", $"Delete all {all.Count} alarms?", "Delete All", "Cancel");
        if (!confirm) return;

        foreach (var alarm in all)
        {
            _scheduler.Cancel(alarm.Id);
        }

        int removed = _store.DeleteAll();
        _selectedIds.Clear();
        _isSelectMode = false;
        _selectToolbarItem.Text = "Select";
        _bulkActionsBar.IsVisible = false;
        ShowStatus($"Deleted all {removed} alarm(s).");
        RenderAlarms();
    }

    private void OnStopRingingClicked(object? sender, EventArgs e)
    {
        var context = global::Android.App.Application.Context;
        var stopIntent = new global::Android.Content.Intent(context, typeof(AlarmReceiver));
        stopIntent.SetAction(AlarmReceiver.ActionStopAlarm);
        context.SendBroadcast(stopIntent);
    }

    private void OnRingingStateChanged()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _ringingBanner.IsVisible = AlarmAudioEngine.IsRinging;
        });
    }

    private void ShowStatus(string message)
    {
        _statusDismissCts?.Cancel();
        var cts = new CancellationTokenSource();
        _statusDismissCts = cts;

        _statusLabel.Text = message;
        _statusBanner.IsVisible = true;

        _ = AutoDismissStatusAsync(cts.Token);
    }

    private void HideStatus()
    {
        _statusDismissCts?.Cancel();
        _statusBanner.IsVisible = false;
    }

    private async Task AutoDismissStatusAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(2500, ct);
            MainThread.BeginInvokeOnMainThread(() => _statusBanner.IsVisible = false);
        }
        catch (TaskCanceledException)
        {
            // Replaced by a newer status message or explicitly hidden.
        }
    }

    private void UpdateBulkDeleteCount()
    {
        _deleteSelectedButton.Text = $"Delete ({_selectedIds.Count})";
    }

    private static Button CreatePillButton(string text, string bgHex, string fgHex, EventHandler clicked)
    {
        var btn = new Button
        {
            Text = text,
            BackgroundColor = Color.FromArgb(bgHex),
            TextColor = Color.FromArgb(fgHex),
            FontSize = 12,
            Padding = new Thickness(12, 7),
            CornerRadius = 10
        };
        btn.Clicked += clicked;
        return btn;
    }
}
