namespace FastAlarm.Models;

[Flags]
public enum AlarmDays
{
    None = 0,
    Monday = 1 << 0,
    Tuesday = 1 << 1,
    Wednesday = 1 << 2,
    Thursday = 1 << 3,
    Friday = 1 << 4,
    Saturday = 1 << 5,
    Sunday = 1 << 6,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekends = Saturday | Sunday,
    EveryDay = Weekdays | Weekends
}

public sealed class AlarmItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Hour { get; set; } = 8;
    public int Minute { get; set; } = 30;
    public string Label { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public AlarmDays RepeatDays { get; set; } = AlarmDays.None;
    public string? SoundUri { get; set; }
    public string SoundName { get; set; } = "Default Alarm";
    public bool Vibrate { get; set; } = true;

    public string TimeDisplay => $"{Hour:D2}:{Minute:D2}";

    public string RepeatDisplay => RepeatDays switch
    {
        AlarmDays.None => "Once",
        AlarmDays.EveryDay => "Every day",
        AlarmDays.Weekdays => "Weekdays",
        AlarmDays.Weekends => "Weekends",
        _ => string.Join(", ", GetSelectedDayNames())
    };

    private IEnumerable<string> GetSelectedDayNames()
    {
        if (RepeatDays.HasFlag(AlarmDays.Monday)) yield return "Mon";
        if (RepeatDays.HasFlag(AlarmDays.Tuesday)) yield return "Tue";
        if (RepeatDays.HasFlag(AlarmDays.Wednesday)) yield return "Wed";
        if (RepeatDays.HasFlag(AlarmDays.Thursday)) yield return "Thu";
        if (RepeatDays.HasFlag(AlarmDays.Friday)) yield return "Fri";
        if (RepeatDays.HasFlag(AlarmDays.Saturday)) yield return "Sat";
        if (RepeatDays.HasFlag(AlarmDays.Sunday)) yield return "Sun";
    }
}
