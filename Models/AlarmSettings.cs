namespace FastAlarm.Models;

public sealed class AlarmSettings
{
    public string? DefaultSoundUri { get; set; }
    public string DefaultSoundName { get; set; } = "System Default";
    public bool DefaultVibrate { get; set; } = true;
}
