using FastAlarm.Models;

namespace FastAlarm.Services;

public static class AlarmTimeCalculator
{
    public static DateTime GetNextTriggerLocal(AlarmItem alarm, DateTime nowLocal)
    {
        var candidate = new DateTime(
            nowLocal.Year,
            nowLocal.Month,
            nowLocal.Day,
            alarm.Hour,
            alarm.Minute,
            0,
            DateTimeKind.Local);

        if (alarm.RepeatDays == AlarmDays.None)
        {
            if (candidate <= nowLocal)
            {
                candidate = candidate.AddDays(1);
            }
            return candidate;
        }

        for (int offset = 0; offset < 8; offset++)
        {
            var dayCandidate = candidate.AddDays(offset);
            if (dayCandidate <= nowLocal)
            {
                continue;
            }

            if (MatchesDayOfWeek(alarm.RepeatDays, dayCandidate.DayOfWeek))
            {
                return dayCandidate;
            }
        }

        return candidate.AddDays(1);
    }

    public static bool MatchesDayOfWeek(AlarmDays repeatDays, DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => repeatDays.HasFlag(AlarmDays.Monday),
        DayOfWeek.Tuesday => repeatDays.HasFlag(AlarmDays.Tuesday),
        DayOfWeek.Wednesday => repeatDays.HasFlag(AlarmDays.Wednesday),
        DayOfWeek.Thursday => repeatDays.HasFlag(AlarmDays.Thursday),
        DayOfWeek.Friday => repeatDays.HasFlag(AlarmDays.Friday),
        DayOfWeek.Saturday => repeatDays.HasFlag(AlarmDays.Saturday),
        DayOfWeek.Sunday => repeatDays.HasFlag(AlarmDays.Sunday),
        _ => false
    };
}
