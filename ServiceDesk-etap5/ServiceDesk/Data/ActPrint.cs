using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Data;

/// <summary>
/// Журнал друку акта: кожен друк (оригінал або дублікат) — окремий рядок.
/// Ім'я працівника зберігаємо текстом, щоб журнал не змінювався при перейменуванні користувача.
/// </summary>
public class ActPrint
{
    public int Id { get; set; }

    public int RecordId { get; set; }
    public ServiceRecord Record { get; set; } = null!;

    public DateTime PrintedAt { get; set; }

    [MaxLength(450)]
    public string PrintedById { get; set; } = "";

    [MaxLength(100)]
    public string PrintedByName { get; set; } = "";

    /// <summary>true, якщо до цього акт уже друкувався.</summary>
    public bool IsDuplicate { get; set; }
}
