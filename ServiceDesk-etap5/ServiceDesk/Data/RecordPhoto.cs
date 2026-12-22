using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Data;

/// <summary>Фото до запису. Сам файл лежить на диску в App_Data/photos, у базі лише його ім'я.</summary>
public class RecordPhoto
{
    public int Id { get; set; }

    public int RecordId { get; set; }
    public ServiceRecord Record { get; set; } = null!;

    [MaxLength(100)]
    public string FileName { get; set; } = "";

    public DateTime UploadedAt { get; set; }
}
