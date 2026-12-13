namespace BuildingLightingSystem.Sensors;

public class MotionSensor : Sensor
{
    public bool IsMotionDetected { get; set; }

    public MotionScenario Scenario { get; set; } = MotionScenario.Auto;

    public MotionSensor(bool initialState) : base("motion", "bool")
    {
        IsMotionDetected = initialState;
        Value = initialState ? 1 : 0;
    }

    public bool CheckMotion() => IsMotionDetected;

    public override double ReadValue()
    {
        switch (Scenario)
        {
            case MotionScenario.Present:
                IsMotionDetected = true;
                break;
            case MotionScenario.Absent:
                IsMotionDetected = false;
                break;
            default:
                if (Rng.NextDouble() < 0.3)
                    IsMotionDetected = !IsMotionDetected;
                break;
        }

        Value = IsMotionDetected ? 1 : 0;
        return Value;
    }
}
