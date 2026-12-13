using LightingScada.Services;

namespace LightingScada.Models;


public class SetpointRow
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int? OnLevel { get; set; }
    public int? OffLevel { get; set; }
    public string Mode { get; set; } = "—";
    public int RangeMin { get; set; }
    public int RangeMax { get; set; }
    public bool OnWhenAbove { get; set; }
}

public class SettingsViewModel
{
    public IReadOnlyList<AlarmLimit> Limits { get; set; } = new List<AlarmLimit>();
    public IReadOnlyList<SetpointRow> Setpoints { get; set; } = new List<SetpointRow>();
}
