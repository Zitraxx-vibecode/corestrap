using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Bloxstrap.Accounts;

public sealed class AuthenticatedUser
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("displayName")] public string DisplayName { get; set; } = string.Empty;
}

/// <summary>
/// Не публичный, но годами стабильный путь: cookie -> authentication ticket.
/// Эндпоинты могут меняться без предупреждения — оборачивай в try/catch и логируй.
/// </summary>
public sealed class RobloxAuthService
{
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private readonly HttpClient _http = new();

    private static HttpRequestMessage NewRequest(HttpMethod method, string url, string cookie)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.TryAddWithoutValidation("Cookie", $".ROBLOSECURITY={cookie}");
        req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        req.Headers.TryAddWithoutValidation("Referer", "https://www.roblox.com/");
        req.Headers.TryAddWithoutValidation("Origin", "https://www.roblox.com");
        return req;
    }

    /// <summary>Проверка cookie и получение актуальных Username / DisplayName / UserId.</summary>
    public async Task<AuthenticatedUser?> GetAuthenticatedUserAsync(string cookie, CancellationToken ct = default)
    {
        using var req = NewRequest(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated", cookie);
        using var res = await _http.SendAsync(req, ct);

        if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) return null;
        res.EnsureSuccessStatusCode();

        return await res.Content.ReadFromJsonAsync<AuthenticatedUser>(cancellationToken: ct);
    }

    /// <summary>POST /v1/authentication-ticket: первый вызов -> 403 + X-CSRF-TOKEN, повтор с заголовком.</summary>
    public async Task<string> GetAuthenticationTicketAsync(string cookie, CancellationToken ct = default)
    {
        const string url = "https://auth.roblox.com/v1/authentication-ticket";
        string? csrf = null;

        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var req = NewRequest(HttpMethod.Post, url, cookie);
            req.Content = new StringContent(string.Empty);
            req.Headers.TryAddWithoutValidation("RBX-For-Gameauth", "true");
            if (csrf is not null) req.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);

            using var res = await _http.SendAsync(req, ct);

            if (res.StatusCode == HttpStatusCode.Forbidden && attempt == 0)
            {
                csrf = res.Headers.TryGetValues("x-csrf-token", out var values) ? values.FirstOrDefault() : null;
                if (csrf is null) throw new InvalidOperationException("Roblox не выдал CSRF-токен");
                continue;
            }

            if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new InvalidOperationException("Сессия недействительна — нужен повторный вход");

            res.EnsureSuccessStatusCode();

            if (!res.Headers.TryGetValues("rbx-authentication-ticket", out var tickets))
                throw new InvalidOperationException("В ответе нет rbx-authentication-ticket");

            return tickets.First();
        }

        throw new InvalidOperationException("Не удалось получить authentication ticket");
    }
}