namespace BestGuest.Services;

public static class TelegramUsernameHelper
{
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var value = input.Trim().TrimStart('@').ToLowerInvariant();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static string Display(string? username)
        => string.IsNullOrWhiteSpace(username) ? "" : $"@{username}";
}
