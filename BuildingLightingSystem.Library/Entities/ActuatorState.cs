namespace BuildingLightingSystem.Entities;

/// <summary>Стан виконавчого механізму, що прийшов з MQTT.</summary>
public class ActuatorState
{
    public string Topic { get; set; } = "";
    public bool IsOn { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset ChangedAtUtc { get; set; }
}
