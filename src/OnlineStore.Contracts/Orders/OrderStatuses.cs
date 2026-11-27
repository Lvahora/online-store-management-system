namespace OnlineStore.Contracts.Orders;

public static class OrderStatuses
{
    public const string New = "New";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = new[] { New, Processing, Shipped, Delivered, Cancelled };

    public static string? Next(string status) => status switch
    {
        New => Processing,
        Processing => Shipped,
        Shipped => Delivered,
        _ => null
    };

    public static string Title(string status) => status switch
    {
        New => "Новый",
        Processing => "В обработке",
        Shipped => "Отправлен",
        Delivered => "Доставлен",
        Cancelled => "Отменён",
        _ => status
    };
}
