namespace LightingScada.Services;


public class AlarmLimit
{
    public string Topic { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Max { get; set; }
    public int RangeMin { get; set; }
    public int RangeMax { get; set; }
}


public class AlarmSettingsService
{
    private readonly object _lock = new();

    private readonly List<AlarmLimit> _limits = new()
    {
        new AlarmLimit
        {
            Topic = "lighting/1/sensors/room1/light",
            Name = "Освітленість (room1)",
            Unit = "лк",
            Max = 350,
            RangeMin = 0,
            RangeMax = 1000
        }
    };

    public IReadOnlyList<AlarmLimit> GetAll()
    {
        lock (_lock)
        {
            return _limits.Select(l => new AlarmLimit
            {
                Topic = l.Topic, Name = l.Name, Unit = l.Unit,
                Max = l.Max, RangeMin = l.RangeMin, RangeMax = l.RangeMax
            }).ToList();
        }
    }

    public int GetMax(string topic)
    {
        lock (_lock)
        {
            return _limits.FirstOrDefault(l => l.Topic == topic)?.Max ?? int.MaxValue;
        }
    }

  
    public bool UpdateMax(string topic, int max)
    {
        lock (_lock)
        {
            AlarmLimit? limit = _limits.FirstOrDefault(l => l.Topic == topic);
            if (limit == null || max < limit.RangeMin || max > limit.RangeMax)
            {
                return false;
            }
            limit.Max = max;
            return true;
        }
    }
}
