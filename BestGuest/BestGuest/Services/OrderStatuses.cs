namespace BestGuest.Services;

public static class OrderStatuses
{
    public const string InProcessing = "\u0412 \u043e\u0431\u0440\u043e\u0431\u0446\u0456";
    public const string Preparing = "\u0413\u043e\u0442\u0443\u0454\u0442\u044c\u0441\u044f";
    public const string Shipped = "\u0412\u0456\u0434\u043f\u0440\u0430\u0432\u043b\u0435\u043d\u043e";
    public const string Completed = "\u0412\u0438\u043a\u043e\u043d\u0430\u043d\u043e";

    public static string? FromCallbackCode(string code) => code switch
    {
        "process" => InProcessing,
        "ready" => Preparing,
        "sent" => Shipped,
        "done" => Completed,
        _ => null
    };
}
