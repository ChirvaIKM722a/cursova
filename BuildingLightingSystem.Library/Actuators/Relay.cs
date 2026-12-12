namespace BuildingLightingSystem.Actuators;

public class Relay : IActuator
{
    public bool IsOn { get; private set; }

    public void TurnOn()
    {
        IsOn = true;
        Console.WriteLine("Реле: Живлення світильників УВІМКНЕНО.");
    }

    public void TurnOff()
    {
        IsOn = false;
        Console.WriteLine("Реле: Живлення світильників ВИМКНЕНО.");
    }
}
