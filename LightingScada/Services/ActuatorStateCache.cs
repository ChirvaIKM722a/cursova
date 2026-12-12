using System.Collections.Concurrent;
using BuildingLightingSystem.Entities;

namespace LightingScada.Services;

/// <summary>Потокобезпечний кеш останнього стану кожного виконавчого механізму (за MQTT-топіком).</summary>
public class ActuatorStateCache
{
    private readonly ConcurrentDictionary<string, ActuatorState> _states = new();

    public void Update(ActuatorState state) => _states[state.Topic] = state;

    public List<ActuatorState> GetAll() => _states.Values.ToList();
}
