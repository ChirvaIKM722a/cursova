namespace BuildingLightingSystem.Entities;

/// <summary>Стан виконавчого механізму, що прийшов з MQTT.</summary>
public class ActuatorState
{
    public string Topic { get; set; } = "";
    public bool IsOn { get; set; }

    // "auto" — механізмом керує правило з гістерезисом, "manual" — команда оператора
    public string Mode { get; set; } = "auto";

    // Поточні уставки правила (рівень вмикання та вимикання)
    public double OnLevel { get; set; }
    public double OffLevel { get; set; }

    public string Reason { get; set; } = "";
    public DateTimeOffset ChangedAtUtc { get; set; }
}
