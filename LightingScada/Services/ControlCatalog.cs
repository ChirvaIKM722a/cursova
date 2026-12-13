using BuildingLightingSystem.Entities;

namespace LightingScada.Services;

/// <summary>Механізм, яким можна керувати з вебінтерфейсу.</summary>
public record ControlledActuator(
    string Key,
    string Name,
    string StateTopic,
    string CommandTopic,
    int RangeMin,
    int RangeMax,
    bool OnWhenAbove);

/// <summary>Перелік механізмів, команди для яких приймає сервер (захист від довільних тем).</summary>
public static class ControlCatalog
{
    public static readonly IReadOnlyList<ControlledActuator> All =
    [
        new("lighting", "Освітлення", Topics.LightingState, Topics.LightingCommand, 0, 1000, false),
        new("dimmer", "Димер", Topics.DimmerState, Topics.DimmerCommand, 0, 1000, false),
    ];

    public static ControlledActuator? Find(string? key) =>
        All.FirstOrDefault(a => a.Key == key);
}
