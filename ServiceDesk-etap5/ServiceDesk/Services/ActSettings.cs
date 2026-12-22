namespace ServiceDesk.Services;

/// <summary>
/// Текст і реквізити акта. Читаються з файлу actsettings.json (розділ "Act").
/// Файл можна редагувати без зупинки програми: зміни підхоплюються при наступному відкритті акта.
/// </summary>
public class ActSettings
{
    public string ServiceName { get; set; } = "Назва сервісу";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Title { get; set; } = "АКТ ПРИЙМАННЯ";

    /// <summary>Абзаци умов; кожен елемент списку друкується окремим абзацом.</summary>
    public List<string> Terms { get; set; } = new();

    public string Footer { get; set; } = "";
}
