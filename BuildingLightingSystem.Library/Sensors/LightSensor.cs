namespace BuildingLightingSystem.Sensors;

public class LightSensor : Sensor
{
    public double CurrentLightLevel { get; set; }

    // Сценарій імітації: нормальний режим, темрява або сильне світло (аварійний режим)
    public LightScenario Scenario { get; set; } = LightScenario.Normal;

    public LightSensor(double initialLevel) : base("light", "lx")
    {
        CurrentLightLevel = initialLevel;
        Value = initialLevel;
    }

    public double GetLightLevel() => CurrentLightLevel;

    public override double ReadValue()
    {
        double noise = Rng.NextDouble() * 20 - 10;

        switch (Scenario)
        {
            case LightScenario.Dark:
                CurrentLightLevel += (60 - CurrentLightLevel) * 0.4 + noise;
                break;
            case LightScenario.Bright:
                CurrentLightLevel += (800 - CurrentLightLevel) * 0.4 + noise;
                break;
            default:
                CurrentLightLevel += Rng.NextDouble() * 120 - 60;
                break;
        }

        CurrentLightLevel = Math.Clamp(CurrentLightLevel, 0, 1000);
        Value = CurrentLightLevel;
        return Value;
    }
}
