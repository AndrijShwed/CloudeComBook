using System.Text.Json;

namespace CloudComBook.Web.Services;

public static class JwtHelper
{
    public static DateTimeOffset? GetExpiration(string? jwt)
    {
        if (string.IsNullOrWhiteSpace(jwt))
            return null;

        try
        {
            var parts = jwt.Split('.');
            if (parts.Length != 3)
                return null;

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            using var json = JsonDocument.Parse(Convert.FromBase64String(payload));
            if (!json.RootElement.TryGetProperty("exp", out var expProp))
                return null;

            return DateTimeOffset.FromUnixTimeSeconds(expProp.GetInt64());
        }
        catch
        {
            return null;
        }
    }

    public static bool IsExpired(string? jwt, TimeSpan? clockSkew = null)
    {
        var exp = GetExpiration(jwt);
        return exp is null || exp <= DateTimeOffset.UtcNow.Add(clockSkew ?? TimeSpan.FromMinutes(1));
    }
}
