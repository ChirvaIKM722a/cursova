using BuildingLightingSystem.Entities;
using System.Globalization;
using System.Text;
using LightingScada.Data;
using LightingScada.Notifications;
using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LightingScada.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly SensorDataStore _store;
    private readonly ActuatorStateCache _actuatorCache;
    private readonly SchemeConfigService _scheme;
    private readonly AlarmMonitor _alarmMonitor;
    private readonly ApplicationDbContext _db;

    public HomeController(
        SensorDataStore store,
        ActuatorStateCache actuatorCache,
        SchemeConfigService scheme,
        AlarmMonitor alarmMonitor,
        ApplicationDbContext db)
    {
        _store = store;
        _actuatorCache = actuatorCache;
        _scheme = scheme;
        _alarmMonitor = alarmMonitor;
        _db = db;
    }

    // Сторінка мнемосхеми: моделлю є список механізмів, які малюються на схемі
    public IActionResult Index() => View(_scheme.GetActuators());

    // Актуальні показання та перелік датчиків в аварійному стані (перевірка меж виконується на сервері)
    [HttpGet]
    public IActionResult GetSensors() =>
        Json(new
        {
            connected = _store.IsConnected,
            sensors = _store.GetAll(),
            alarms = _alarmMonitor.GetActiveTopics()
        });

    // Поточний стан виконавчих механізмів у форматі JSON
    [HttpGet]
    public IActionResult Actuators() => Json(_actuatorCache.GetAll());

    // Зберігає поточні показання з пам'яті в базу даних
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanSaveReadings")]
    public async Task<IActionResult> Save()
    {
        string userName = User.Identity?.Name ?? "unknown";
        foreach (var r in _store.GetAll())
        {
            _db.SensorSamples.Add(new SensorSample
            {
                Topic = r.Topic,
                Value = r.Value,
                Unit = r.Unit,
                MeasuredAtUtc = r.MeasuredAtUtc,
                SavedBy = userName
            });
        }
        await _db.SaveChangesAsync();
        return RedirectToAction("History");
    }

    // Історія показань: фільтр за датчиком і періодом, останні 100 записів
    public async Task<IActionResult> History(string? topic, int hours = 24)
    {
        hours = Math.Clamp(hours, 0, 720);

        var samples = await BuildHistoryQuery(topic, hours)
            .OrderByDescending(s => s.Id)
            .Take(100)
            .ToListAsync();

        ViewBag.Topic = topic ?? "";
        ViewBag.Hours = hours;
        return View(samples);
    }

    // Експорт історії у CSV (відкривається в Excel)
    public async Task<IActionResult> ExportCsv(string? topic, int hours = 24)
    {
        hours = Math.Clamp(hours, 0, 720);

        var samples = await BuildHistoryQuery(topic, hours)
            .OrderBy(s => s.MeasuredAtUtc)
            .Take(20000)
            .ToListAsync();

        CultureInfo uk = CultureInfo.GetCultureInfo("uk-UA");
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("Час;Датчик;Значення;Одиниця;Хто зберіг");
        foreach (SensorSample s in samples)
        {
            csv.AppendLine(string.Join(";",
                s.MeasuredAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                TopicNames.Get(s.Topic),
                s.Value.ToString("0.##", uk),
                s.Unit,
                s.SavedBy));
        }

        byte[] bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        return File(bytes, "text/csv", "history.csv");
    }

    private IQueryable<SensorSample> BuildHistoryQuery(string? topic, int hours)
    {
        IQueryable<SensorSample> query = _db.SensorSamples;

        if (!string.IsNullOrEmpty(topic))
        {
            query = query.Where(s => s.Topic == topic);
        }

        if (hours > 0)
        {
            DateTimeOffset from = DateTimeOffset.UtcNow.AddHours(-hours);
            query = query.Where(s => s.MeasuredAtUtc >= from);
        }

        return query;
    }

    // Сторінка, відкрита для всіх відвідувачів
    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        Content("Сталася помилка під час обробки запиту. Спробуйте пізніше.");
}
