using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;

namespace ServiceDesk.Pages.Service;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public List<RecordRow> Rows { get; private set; } = new();

    /// <summary>Легкий рядок списку: беремо з бази лише потрібні колонки.</summary>
    public class RecordRow
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string DeviceType { get; set; } = "";
        public string DeviceModel { get; set; } = "";
        public string WorkType { get; set; } = "";
        public string ClientPhone { get; set; } = "";
        public string? ClientName { get; set; }
        public DateTime Deadline { get; set; }
        public string? CreatedByDisplay { get; set; }
        public string? CreatedByLogin { get; set; }
        public int PhotoCount { get; set; }
        public int PrintCount { get; set; }

        public string CreatedByName =>
            !string.IsNullOrWhiteSpace(CreatedByDisplay) ? CreatedByDisplay! : (CreatedByLogin ?? "");
    }

    public async Task OnGetAsync()
    {
        // Показуємо лише записи «В черзі»; найближчі дедлайни зверху.
        Rows = await _db.Records
            .AsNoTracking()
            .Where(r => r.Status == RequestStatus.InQueue)
            .OrderBy(r => r.Deadline)
            .ThenBy(r => r.Id)
            .Select(r => new RecordRow
            {
                Id = r.Id,
                CreatedAt = r.CreatedAt,
                DeviceType = r.DeviceType,
                DeviceModel = r.DeviceModel,
                WorkType = r.WorkType,
                ClientPhone = r.ClientPhone,
                ClientName = r.ClientName,
                Deadline = r.Deadline,
                CreatedByDisplay = r.CreatedBy.DisplayName,
                CreatedByLogin = r.CreatedBy.UserName,
                PhotoCount = r.Photos.Count,
                PrintCount = r.ActPrints.Count
            })
            .ToListAsync();
    }
}
