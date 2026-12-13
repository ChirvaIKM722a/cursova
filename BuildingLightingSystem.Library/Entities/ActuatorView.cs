namespace BuildingLightingSystem.Entities;

/// <summary>Опис того, як механізм малюється на мнемосхемі: ключ, назва, топік, вид і координати в SVG.</summary>
public class ActuatorView
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
}
