namespace ServiceDesk.Data;

/// <summary>
/// Статус запису. Зараз використовується лише InQueue («В черзі»);
/// решту значень закладено наперед для етапу зі статусами.
/// Значення зберігаються в базі як числа, тому порядок і числа НЕ змінюємо, нові значення додаємо в кінець.
/// </summary>
public enum RequestStatus
{
    InQueue = 0,
    InProgress = 1,
    WaitingParts = 2,
    Ready = 3,
    Issued = 4,
    Cancelled = 5
}

public static class RequestStatusExtensions
{
    public static string Display(this RequestStatus status) => status switch
    {
        RequestStatus.InQueue => "В черзі",
        RequestStatus.InProgress => "В роботі",
        RequestStatus.WaitingParts => "Очікує запчастини/клієнта",
        RequestStatus.Ready => "Готово",
        RequestStatus.Issued => "Видано",
        RequestStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };
}
