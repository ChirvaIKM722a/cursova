namespace BuildingLightingSystem.Entities;

/// <summary>Опис того, як механізм малюється на мнемосхемі: назва, топік, вид (lamp / dimmer) і координати в SVG.</summary>
public class ActuatorView
{
    public string Name { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
}
