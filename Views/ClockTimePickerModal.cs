using FastAlarm.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FastAlarm.Views;

/// <summary>
/// Dark Material You clock time picker with 0ms instant snap from Hour to Minute
/// (zero radial sweep animation) plus optional direct numeric entry.
/// </summary>
public sealed class ClockTimePickerModal : ContentPage
{
    private enum DialMode { Hour, Minute }

    private readonly TaskCompletionSource<(int Hour, int Minute)?> _tcs = new();
    private readonly bool _is24Hour;
    private int _hour;
    private int _minute;
    private bool _isPm;
    private DialMode _mode = DialMode.Hour;
    private bool _isKeyboardMode;

    private readonly Button _hourHeaderBtn;
    private readonly Button _minuteHeaderBtn;
    private readonly Button? _amBtn;
    private readonly Button? _pmBtn;
    private readonly GraphicsView _dialView;
    private readonly ClockDialDrawable _dialDrawable;
    private readonly Grid _keyboardPanel;
    private readonly Entry _hourEntry;
    private readonly Entry _minuteEntry;
    private readonly Button _modeToggleBtn;

    public Task<(int Hour, int Minute)?> ResultTask => _tcs.Task;

    public ClockTimePickerModal(int initialHour, int initialMinute, bool is24Hour)
    {
        _is24Hour = is24Hour;
        _hour = Math.Clamp(initialHour, 0, 23);
        _minute = Math.Clamp(initialMinute, 0, 59);
        _isPm = _hour >= 12;

        BackgroundColor = Color.FromArgb("#CC000000");

        _hourHeaderBtn = CreateTimeBoxButton(FormatHeaderHour(), OnHourHeaderClicked);
        _minuteHeaderBtn = CreateTimeBoxButton($"{_minute:D2}", OnMinuteHeaderClicked);

        var headerRow = new HorizontalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _hourHeaderBtn,
                new Label
                {
                    Text = ":",
                    FontSize = 44,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    VerticalTextAlignment = TextAlignment.Center
                },
                _minuteHeaderBtn
            }
        };

        if (!_is24Hour)
        {
            _amBtn = CreateAmPmButton("AM", () => SetAmPm(false));
            _pmBtn = CreateAmPmButton("PM", () => SetAmPm(true));
            var amPmStack = new VerticalStackLayout
            {
                Spacing = 4,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalOptions = LayoutOptions.Center,
                Children = { _amBtn, _pmBtn }
            };
            headerRow.Children.Add(amPmStack);
        }

        _dialDrawable = new ClockDialDrawable(
            () => _mode == DialMode.Hour,
            () => _is24Hour,
            () => _is24Hour ? _hour : To12Hour(_hour),
            () => _minute);

        _dialView = new GraphicsView
        {
            Drawable = _dialDrawable,
            WidthRequest = 264,
            HeightRequest = 264,
            HorizontalOptions = LayoutOptions.Center
        };
        _dialView.StartInteraction += OnDialTouch;
        _dialView.DragInteraction += OnDialTouch;
        _dialView.EndInteraction += OnDialTouchEnd;

        _hourEntry = CreateNumericEntry(FormatHeaderHour(), _is24Hour ? "00-23" : "1-12");
        _minuteEntry = CreateNumericEntry($"{_minute:D2}", "00-59");
        _hourEntry.TextChanged += (_, e) =>
        {
            if (int.TryParse(e.NewTextValue, out int val))
            {
                if (_is24Hour && val is >= 0 and <= 23) _hour = val;
                else if (!_is24Hour && val is >= 1 and <= 12) _hour = From12Hour(val, _isPm);
                RefreshVisuals(syncEntries: false);
            }
        };
        _minuteEntry.TextChanged += (_, e) =>
        {
            if (int.TryParse(e.NewTextValue, out int val) && val is >= 0 and <= 59)
            {
                _minute = val;
                RefreshVisuals(syncEntries: false);
            }
        };

        _keyboardPanel = new Grid
        {
            IsVisible = false,
            ColumnSpacing = 12,
            Padding = new Thickness(0, 16),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        _keyboardPanel.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "Hour", TextColor = Color.FromArgb("#9AA0A6"), FontSize = 12, HorizontalTextAlignment = TextAlignment.Center },
                _hourEntry
            }
        }, 0, 0);
        _keyboardPanel.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "Minute", TextColor = Color.FromArgb("#9AA0A6"), FontSize = 12, HorizontalTextAlignment = TextAlignment.Center },
                _minuteEntry
            }
        }, 1, 0);

        _modeToggleBtn = new Button
        {
            Text = "⌨",
            FontSize = 18,
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#C4C7D0"),
            Padding = new Thickness(8, 4)
        };
        _modeToggleBtn.Clicked += OnToggleKeyboardMode;

        var cancelBtn = new Button
        {
            Text = "Cancel",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#A8C7FA"),
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(14, 8)
        };
        cancelBtn.Clicked += async (_, _) => await CloseAsync(null);

        var okBtn = new Button
        {
            Text = "OK",
            BackgroundColor = Color.FromArgb("#A8C7FA"),
            TextColor = Color.FromArgb("#041E49"),
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 18,
            Padding = new Thickness(20, 8)
        };
        okBtn.Clicked += async (_, _) => await CloseAsync((_hour, _minute));

        var footerGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        footerGrid.Add(_modeToggleBtn, 0, 0);
        footerGrid.Add(cancelBtn, 2, 0);
        footerGrid.Add(okBtn, 3, 0);

        var card = new Border
        {
            BackgroundColor = Color.FromArgb("#1C1F26"),
            Stroke = Color.FromArgb("#2F333D"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 28 },
            Padding = new Thickness(22, 20),
            WidthRequest = 328,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new VerticalStackLayout
            {
                Spacing = 18,
                Children =
                {
                    new Label
                    {
                        Text = "Select time",
                        TextColor = Color.FromArgb("#C4C7D0"),
                        FontSize = 13,
                        FontAttributes = FontAttributes.Bold
                    },
                    headerRow,
                    _dialView,
                    _keyboardPanel,
                    footerGrid
                }
            }
        };

        var root = new Grid();
        var backdropTap = new TapGestureRecognizer();
        backdropTap.Tapped += async (_, _) => await CloseAsync(null);
        var backdrop = new BoxView { Color = Colors.Transparent };
        backdrop.GestureRecognizers.Add(backdropTap);

        root.Add(backdrop);
        root.Add(card);
        Content = root;

        RefreshVisuals(syncEntries: true);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

    private void OnHourHeaderClicked(object? sender, EventArgs e)
    {
        _mode = DialMode.Hour;
        RefreshVisuals(syncEntries: false);
    }

    private void OnMinuteHeaderClicked(object? sender, EventArgs e)
    {
        _mode = DialMode.Minute;
        RefreshVisuals(syncEntries: false);
    }

    private void OnToggleKeyboardMode(object? sender, EventArgs e)
    {
        _isKeyboardMode = !_isKeyboardMode;
        _dialView.IsVisible = !_isKeyboardMode;
        _keyboardPanel.IsVisible = _isKeyboardMode;
        _modeToggleBtn.Text = _isKeyboardMode ? "🕒" : "⌨";
        RefreshVisuals(syncEntries: true);
    }

    private void SetAmPm(bool isPm)
    {
        if (_isPm == isPm) return;
        _isPm = isPm;
        _hour = From12Hour(To12Hour(_hour), _isPm);
        RefreshVisuals(syncEntries: true);
    }

    private void OnDialTouch(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        ApplyDialPoint(e.Touches[0]);
    }

    private void OnDialTouchEnd(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length > 0)
        {
            ApplyDialPoint(e.Touches[0]);
        }

        // Instant 0ms snap to Minute dial as soon as Hour is released (no sweep animation).
        if (_mode == DialMode.Hour)
        {
            _mode = DialMode.Minute;
            RefreshVisuals(syncEntries: true);
        }
    }

    private void ApplyDialPoint(PointF p)
    {
        float cx = (float)(_dialView.Width / 2.0);
        float cy = (float)(_dialView.Height / 2.0);
        float dx = p.X - cx;
        float dy = p.Y - cy;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        float radius = MathF.Min(cx, cy);

        // Angle in degrees where 12 o'clock is 0°, clockwise positive [0, 360).
        double angleDeg = Math.Atan2(dy, dx) * (180.0 / Math.PI) + 90.0;
        if (angleDeg < 0) angleDeg += 360.0;

        if (_mode == DialMode.Hour)
        {
            int sector = (int)Math.Round(angleDeg / 30.0) % 12; // 0..11
            if (_is24Hour)
            {
                bool innerRing = dist < radius * 0.63f;
                // Outer ring: 00, 01..11 | Inner ring: 12, 13..23
                _hour = innerRing ? sector + 12 : sector;
            }
            else
            {
                int h12 = sector == 0 ? 12 : sector;
                _hour = From12Hour(h12, _isPm);
            }
        }
        else
        {
            int minute = (int)Math.Round(angleDeg / 6.0) % 60;
            _minute = minute;
        }

        RefreshVisuals(syncEntries: true);
    }

    private void RefreshVisuals(bool syncEntries)
    {
        _hourHeaderBtn.Text = FormatHeaderHour();
        _minuteHeaderBtn.Text = $"{_minute:D2}";

        bool hourActive = _mode == DialMode.Hour;
        _hourHeaderBtn.BackgroundColor = hourActive ? Color.FromArgb("#004A77") : Color.FromArgb("#282C34");
        _hourHeaderBtn.TextColor = hourActive ? Color.FromArgb("#C2E7FF") : Color.FromArgb("#E2E2E6");

        _minuteHeaderBtn.BackgroundColor = !hourActive ? Color.FromArgb("#004A77") : Color.FromArgb("#282C34");
        _minuteHeaderBtn.TextColor = !hourActive ? Color.FromArgb("#C2E7FF") : Color.FromArgb("#E2E2E6");

        if (_amBtn is not null && _pmBtn is not null)
        {
            _amBtn.BackgroundColor = !_isPm ? Color.FromArgb("#004A77") : Color.FromArgb("#282C34");
            _amBtn.TextColor = !_isPm ? Color.FromArgb("#C2E7FF") : Color.FromArgb("#9AA0A6");
            _pmBtn.BackgroundColor = _isPm ? Color.FromArgb("#004A77") : Color.FromArgb("#282C34");
            _pmBtn.TextColor = _isPm ? Color.FromArgb("#C2E7FF") : Color.FromArgb("#9AA0A6");
        }

        if (syncEntries)
        {
            string hStr = FormatHeaderHour();
            if (_hourEntry.Text != hStr) _hourEntry.Text = hStr;
            string mStr = $"{_minute:D2}";
            if (_minuteEntry.Text != mStr) _minuteEntry.Text = mStr;
        }

        // Synchronous immediate redraw (0ms snap, zero animation).
        _dialView.Invalidate();
    }

    private async Task CloseAsync((int Hour, int Minute)? result)
    {
        if (!_tcs.TrySetResult(result))
        {
            return;
        }

        await Navigation.PopModalAsync(animated: false);
    }

    private string FormatHeaderHour() => _is24Hour ? $"{_hour:D2}" : $"{To12Hour(_hour):D2}";

    private static int To12Hour(int hour24)
    {
        int h = hour24 % 12;
        return h == 0 ? 12 : h;
    }

    private static int From12Hour(int hour12, bool isPm)
    {
        int baseHour = hour12 % 12;
        return isPm ? baseHour + 12 : baseHour;
    }

    private static Button CreateTimeBoxButton(string text, EventHandler clicked)
    {
        var btn = new Button
        {
            Text = text,
            FontSize = 44,
            FontAttributes = FontAttributes.Bold,
            WidthRequest = 92,
            HeightRequest = 74,
            CornerRadius = 14,
            Padding = 0
        };
        btn.Clicked += clicked;
        return btn;
    }

    private static Button CreateAmPmButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            WidthRequest = 48,
            HeightRequest = 34,
            CornerRadius = 8,
            Padding = 0
        };
        btn.Clicked += (_, _) => onClick();
        return btn;
    }

    private static Entry CreateNumericEntry(string text, string placeholder) => new()
    {
        Text = text,
        Placeholder = placeholder,
        Keyboard = Keyboard.Numeric,
        MaxLength = 2,
        FontSize = 26,
        FontAttributes = FontAttributes.Bold,
        HorizontalTextAlignment = TextAlignment.Center,
        TextColor = Colors.White,
        BackgroundColor = Color.FromArgb("#282C34"),
        HeightRequest = 56
    };

    private sealed class ClockDialDrawable(
        Func<bool> isHourMode,
        Func<bool> is24Hour,
        Func<int> getHour,
        Func<int> getMinute) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float cx = dirtyRect.Center.X;
            float cy = dirtyRect.Center.Y;
            float radius = MathF.Min(dirtyRect.Width, dirtyRect.Height) / 2f;

            // Dark dial surface
            canvas.FillColor = Color.FromArgb("#282C34");
            canvas.FillCircle(cx, cy, radius);

            bool hourMode = isHourMode();
            bool mode24 = is24Hour();
            int selectedHour = getHour();
            int selectedMinute = getMinute();

            float outerR = radius * 0.78f;
            float innerR = radius * 0.49f;

            // Compute selector target point
            float targetR;
            double targetDeg;
            if (hourMode)
            {
                if (mode24)
                {
                    bool inner = selectedHour >= 12;
                    targetR = inner ? innerR : outerR;
                    targetDeg = (selectedHour % 12) * 30.0;
                }
                else
                {
                    targetR = outerR;
                    targetDeg = (selectedHour % 12) * 30.0;
                }
            }
            else
            {
                targetR = outerR;
                targetDeg = selectedMinute * 6.0;
            }

            (float sx, float sy) = PolarToCartesian(cx, cy, targetR, targetDeg);

            // Selector line & bubble
            var accent = Color.FromArgb("#A8C7FA");
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 2.5f;
            canvas.DrawLine(cx, cy, sx, sy);

            canvas.FillColor = accent;
            canvas.FillCircle(cx, cy, 4.5f);
            canvas.FillCircle(sx, sy, 20f);

            // Minute sub-dot when minute isn't a multiple of 5
            if (!hourMode && selectedMinute % 5 != 0)
            {
                canvas.FillColor = Color.FromArgb("#041E49");
                canvas.FillCircle(sx, sy, 3.5f);
            }

            // Draw labels
            if (hourMode)
            {
                if (mode24)
                {
                    // Outer ring: 00..11
                    for (int h = 0; h < 12; h++)
                    {
                        DrawDialLabel(canvas, cx, cy, outerR, h * 30.0, $"{h:D2}", h == selectedHour, 15f);
                    }
                    // Inner ring: 12..23
                    for (int h = 12; h < 24; h++)
                    {
                        DrawDialLabel(canvas, cx, cy, innerR, (h - 12) * 30.0, $"{h:D2}", h == selectedHour, 13f);
                    }
                }
                else
                {
                    for (int i = 0; i < 12; i++)
                    {
                        int display = i == 0 ? 12 : i;
                        DrawDialLabel(canvas, cx, cy, outerR, i * 30.0, display.ToString(), display == selectedHour, 16f);
                    }
                }
            }
            else
            {
                for (int m = 0; m < 60; m += 5)
                {
                    DrawDialLabel(canvas, cx, cy, outerR, m * 6.0, $"{m:D2}", m == selectedMinute, 15f);
                }
            }
        }

        private static void DrawDialLabel(
            ICanvas canvas,
            float cx,
            float cy,
            float r,
            double angleDeg,
            string text,
            bool isSelected,
            float fontSize)
        {
            (float x, float y) = PolarToCartesian(cx, cy, r, angleDeg);
            canvas.FontColor = isSelected ? Color.FromArgb("#041E49") : Color.FromArgb("#E2E2E6");
            canvas.FontSize = fontSize;
            canvas.DrawString(
                text,
                x - 20f,
                y - 16f,
                40f,
                32f,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }

        private static (float X, float Y) PolarToCartesian(float cx, float cy, float r, double angleDeg)
        {
            double rad = (angleDeg - 90.0) * (Math.PI / 180.0);
            return (cx + r * (float)Math.Cos(rad), cy + r * (float)Math.Sin(rad));
        }
    }
}
