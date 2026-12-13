using BuildingLightingSystem.Entities;

namespace LightingScada.Services;

public class SchemeConfigService
{

    private readonly List<ActuatorView> _actuators = new()
    {
        new ActuatorView
        {
            Key = "lighting", Name = "Освітлення", Topic = "lighting/1/actuators/lighting/state",
            Kind = "lamp", X = 260, Y = 252
        },
        new ActuatorView
        {
            Key = "dimmer", Name = "Димер", Topic = "lighting/1/actuators/dimmer/state",
            Kind = "dimmer", X = 260, Y = 322
        }
    };

    public IReadOnlyList<ActuatorView> GetActuators() => _actuators;
}
