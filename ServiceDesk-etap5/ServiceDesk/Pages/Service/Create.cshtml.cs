using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Services;

namespace ServiceDesk.Pages.Service;

public class CreateModel : PageModel
{
    /// <summary>Службове значення пункту «Свій варіант…» у списку видів робіт.</summary>
    public const string CustomChoice = "__custom";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PhotoService _photos;

    private HashSet<string> _workTypeNames = new();

    public CreateModel(AppDbContext db, UserManager<ApplicationUser> userManager, PhotoService photos)
    {
        _db = db;
        _userManager = userManager;
        _photos = photos;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    /// <summary>Фото (до 2 шт.). Прив'язується до поля форми з name="Photos".</summary>
    [BindProperty]
    public List<IFormFile> Photos { get; set; } = new();

    public List<SelectListItem> DeviceTypeItems { get; private set; } = new();
    public List<SelectListItem> WorkTypeItems { get; private set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Вкажіть номер телефону")]
        [RegularExpression(@"^\+?[0-9\s\-()]{7,25}$",
            ErrorMessage = "Номер телефону: лише цифри, пробіли, дужки та дефіс; можна починати з +")]
        [Display(Name = "Номер телефону")]
        public string Phone { get; set; } = "";

        [StringLength(100, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Ім'я клієнта (необов'язково)")]
        public string? ClientName { get; set; }

        [StringLength(100, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Telegram / Viber (необов'язково)")]
        public string? Messenger { get; set; }

        [Required(ErrorMessage = "Оберіть тип пристрою")]
        [Display(Name = "Тип пристрою")]
        public string DeviceType { get; set; } = "";

        [Required(ErrorMessage = "Вкажіть модель або що саме прийнято")]
        [StringLength(200, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Модель / що саме прийнято")]
        public string DeviceModel { get; set; } = "";

        [StringLength(1000, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Комплектація і стан (необов'язково)")]
        public string? Accessories { get; set; }

        [Required(ErrorMessage = "Оберіть вид робіт")]
        [Display(Name = "Вид робіт")]
        public string WorkTypeChoice { get; set; } = "";

        [StringLength(150, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Свій вид робіт")]
        public string? CustomWorkType { get; set; }

        [StringLength(2000, ErrorMessage = "Максимум {1} символів")]
        [Display(Name = "Опис (необов'язково)")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Вкажіть дедлайн")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Дедлайн виконання")]
        public DateTime? Deadline { get; set; }
    }

    public async Task OnGetAsync()
    {
        await LoadListsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadListsAsync();

        // --- Додаткові перевірки, яких не вистачає атрибутам ---
        if (!string.IsNullOrEmpty(Input.DeviceType) && !DeviceTypes.All.Contains(Input.DeviceType))
        {
            ModelState.AddModelError("Input.DeviceType", "Оберіть тип пристрою зі списку.");
        }

        var workType = "";
        if (Input.WorkTypeChoice == CustomChoice)
        {
            workType = (Input.CustomWorkType ?? "").Trim();
            if (workType.Length == 0)
            {
                ModelState.AddModelError("Input.CustomWorkType", "Впишіть свій вид робіт.");
            }
        }
        else if (!string.IsNullOrEmpty(Input.WorkTypeChoice))
        {
            if (!_workTypeNames.Contains(Input.WorkTypeChoice))
            {
                ModelState.AddModelError("Input.WorkTypeChoice", "Оберіть вид робіт зі списку.");
            }
            workType = Input.WorkTypeChoice;
        }

        if (Input.Deadline.HasValue && Input.Deadline.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError("Input.Deadline", "Дедлайн не може бути в минулому.");
        }

        // Порожнє поле вибору файлів браузер надсилає як файл нульової довжини, такі пропускаємо.
        var files = Photos.Where(f => f != null && f.Length > 0).ToList();
        if (files.Count > PhotoService.MaxPhotosPerRecord)
        {
            ModelState.AddModelError("Photos", $"Можна додати не більше {PhotoService.MaxPhotosPerRecord} фото.");
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        // --- Спершу зберігаємо фото на диск, і лише потім запис у базу ---
        var savedFiles = new List<string>();
        try
        {
            foreach (var file in files)
            {
                savedFiles.Add(await _photos.SaveAsync(file));
            }
        }
        catch (PhotoException ex)
        {
            foreach (var name in savedFiles)
            {
                _photos.Delete(name);
            }

            ModelState.AddModelError("Photos", ex.Message);
            return Page();
        }

        var record = new ServiceRecord
        {
            CreatedAt = DateTime.Now,
            Status = RequestStatus.InQueue,
            ClientPhone = Input.Phone.Trim(),
            ClientName = Clean(Input.ClientName),
            Messenger = Clean(Input.Messenger),
            DeviceType = Input.DeviceType,
            DeviceModel = Input.DeviceModel.Trim(),
            Accessories = Clean(Input.Accessories),
            WorkType = workType,
            Description = Clean(Input.Description),
            Deadline = Input.Deadline!.Value.Date,
            CreatedById = userId,
            Photos = savedFiles
                .Select(name => new RecordPhoto { FileName = name, UploadedAt = DateTime.Now })
                .ToList()
        };

        _db.Records.Add(record);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            foreach (var name in savedFiles)
            {
                _photos.Delete(name);
            }
            throw;
        }

        // Номер уже присвоєно: одразу відкриваємо акт і запускаємо друк.
        return RedirectToPage("/Service/Act", new { id = record.Id, print = 1 });
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private async Task LoadListsAsync()
    {
        var names = await _db.WorkTypeTemplates
            .AsNoTracking()
            .Where(w => w.IsActive)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Name)
            .Select(w => w.Name)
            .ToListAsync();

        _workTypeNames = names.ToHashSet();

        WorkTypeItems = names.Select(n => new SelectListItem(n, n)).ToList();
        WorkTypeItems.Add(new SelectListItem("Свій варіант…", CustomChoice));

        DeviceTypeItems = DeviceTypes.All.Select(t => new SelectListItem(t, t)).ToList();
    }
}
