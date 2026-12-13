using BuildingLightingSystem.Entities;

namespace LightingScada.Services;


public static class TopicNames
{
    public static string Get(string topic) => topic switch
    {
        Topics.SensorLight => "Освітленість",
        Topics.SensorMotion => "Рух / присутність",
        _ => topic
    };
}
