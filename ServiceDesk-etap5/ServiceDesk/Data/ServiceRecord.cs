using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Data;

/// <summary>
/// Запис сервісу: один прийнятий пристрій (або набір комплектуючих).
/// Id одночасно є номером запису: база сама видає 1, 2, 3 ... по зростанню,
/// і номер ніколи не повторюється, навіть якщо запис видалити.
/// </summary>
public class ServiceRecord
{
    /// <summary>Номер запису (той, що наклеюється на пристрій і друкується в акті).</summary>
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.InQueue;

    [MaxLength(32)]
    public string ClientPhone { get; set; } = "";

    [MaxLength(100)]
    public string? ClientName { get; set; }

    /// <summary>Telegram або Viber клієнта (нік або номер).</summary>
    [MaxLength(100)]
    public string? Messenger { get; set; }

    [MaxLength(50)]
    public string DeviceType { get; set; } = "";

    /// <summary>Модель або опис того, що саме прийнято.</summary>
    [MaxLength(200)]
    public string DeviceModel { get; set; } = "";

    /// <summary>Комплектація та візуальний стан при прийманні.</summary>
    [MaxLength(1000)]
    public string? Accessories { get; set; }

    /// <summary>Вид робіт (текст). Зберігаємо саме текст, щоб зміна шаблонів не міняла старі записи.</summary>
    [MaxLength(150)]
    public string WorkType { get; set; } = "";

    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>Дедлайн виконання робіт (важлива лише дата).</summary>
    public DateTime Deadline { get; set; }

    /// <summary>Хто прийняв пристрій (автор запису).</summary>
    public string CreatedById { get; set; } = "";
    public ApplicationUser CreatedBy { get; set; } = null!;

    /// <summary>Хто взяв у роботу. Поки порожнє, використовуватиметься на етапі зі статусами.</summary>
    public string? AssigneeId { get; set; }
    public ApplicationUser? Assignee { get; set; }

    public List<RecordPhoto> Photos { get; set; } = new();
    public List<ActPrint> ActPrints { get; set; } = new();
}
