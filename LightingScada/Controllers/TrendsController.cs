using BuildingLightingSystem.Entities;
using LightingScada.Data;
using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LightingScada.Controllers;

/// <summary>Графіки (тренди) зміни параметрів у часі за даними з бази даних.</summary>
[Authorize]
public class TrendsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AlarmSettingsService _alarms;

    public TrendsController(ApplicationDbContext db, AlarmSettingsService alarms)
    {
        _db = db;
        _alarms = alarms;
    }

    public IActionResult Index() => View();

    // Точки графіка для вибраного датчика та періоду
    [HttpGet]
    public async Task<IActionResult> Data(string topic, int hours = 6)
    {
        if (topic != Topics.SensorLight && topic != Topics.SensorMotion)
        {
            return BadRequest(new { message = "Невідомий датчик." });
        }

        hours = Math.Clamp(hours, 1, 168);
        DateTimeOffset from = DateTimeOffset.UtcNow.AddHours(-hours);

        var rows = await _db.SensorSamples
            .Where(s => s.Topic == topic && s.MeasuredAtUtc >= from)
            .OrderBy(s => s.MeasuredAtUtc)
            .Select(s => new { s.MeasuredAtUtc, s.Value, s.Unit })
            .ToListAsync();

        // Для великих періодів проріджуємо точки, щоб графік залишався швидким
        int step = Math.Max(1, rows.Count / 600);
        var points = rows
            .Where((_, index) => index % step == 0)
            .Select(r => new { t = r.MeasuredAtUtc, v = r.Value })
            .ToList();

        AlarmLimit? limit = _alarms.GetAll().FirstOrDefault(l => l.Topic == topic);

        return Json(new
        {
            name = TopicNames.Get(topic),
            unit = rows.FirstOrDefault()?.Unit ?? "",
            points,
            min = limit?.Min,
            max = limit?.Max
        });
    }
}
