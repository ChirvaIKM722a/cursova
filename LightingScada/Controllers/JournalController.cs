using LightingScada.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LightingScada.Controllers;

[Authorize] // У наступній роботі доступ можна обмежити роллю Admin
public class JournalController : Controller
{
    private readonly ApplicationDbContext _db;

    public JournalController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        List<LoginEvent> events = await _db.LoginEvents
            .OrderByDescending(e => e.Id)
            .Take(100)
            .ToListAsync();
        return View(events);
    }
}
