using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceDesk.Data;
using ServiceDesk.Services;

namespace ServiceDesk.Pages.Service;

public class ActModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IOptionsSnapshot<ActSettings> _settings;

    public ActModel(AppDbContext db, IOptionsSnapshot<ActSettings> settings)
    {
        _db = db;
        _settings = settings;
    }

    public ServiceRecord Record { get; private set; } = null!;

    public ActSettings Settings => _settings.Value;

    /// <summary>true, якщо акт для цього запису вже друкувався (тоді на акті стоїть «Дублікат»).</summary>
    public bool IsDuplicate { get; private set; }

    /// <summary>true, якщо після завантаження сторінки треба відкрити вікно друку.</summary>
    public bool AutoPrint { get; private set; }

    /// <summary>
    /// /Service/Act/5 — лише перегляд, нічого не записується.
    /// /Service/Act/5?print=1 — друк: рядок у журналі друку і автоматичне вікно друку.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int id, int print = 0)
    {
        var record = await _db.Records
            .Include(r => r.CreatedBy)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        Record = record;
        IsDuplicate = await _db.ActPrints.AnyAsync(p => p.RecordId == id);

        if (print == 1)
        {
            AutoPrint = true;

            var userName = User.FindFirst("DisplayName")?.Value;
            if (string.IsNullOrWhiteSpace(userName))
            {
                userName = User.Identity?.Name ?? "";
            }

            _db.ActPrints.Add(new ActPrint
            {
                RecordId = id,
                PrintedAt = DateTime.Now,
                PrintedById = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                PrintedByName = userName,
                IsDuplicate = IsDuplicate
            });
            await _db.SaveChangesAsync();
        }

        return Page();
    }
}
