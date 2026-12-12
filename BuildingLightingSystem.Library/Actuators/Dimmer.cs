namespace BuildingLightingSystem.Actuators;

public class Dimmer : IActuator
{
    public int BrightnessLevel { get; private set; }

    // Димер вважається увімкненим, коли яскравість більша за нуль
    public bool IsOn => BrightnessLevel > 0;

    public void SetBrightness(int level)
    {
        level = Math.Clamp(level, 0, 100);
        BrightnessLevel = level;
        Console.WriteLine($"Димер: Встановлено рівень яскравості {BrightnessLevel}%.");
    }

    // Для правил з гістерезисом: увімкнено = повна яскравість
    public void TurnOn() => SetBrightness(100);

    public void TurnOff() => SetBrightness(0);
}
