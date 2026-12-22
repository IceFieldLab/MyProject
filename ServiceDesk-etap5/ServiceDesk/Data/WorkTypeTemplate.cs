using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Data;

/// <summary>Шаблон виду робіт для випадаючого списку (діагностика, чистка тощо).</summary>
public class WorkTypeTemplate
{
    public int Id { get; set; }

    [MaxLength(150)]
    public string Name { get; set; } = "";

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
