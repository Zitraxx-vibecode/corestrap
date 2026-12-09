using System.Text.Json.Serialization;

namespace Bloxstrap.Accounts;

/// <summary>
/// Сохранённая учётная запись. Пароль НЕ хранится — только DPAPI-зашифрованная сессионная cookie.
/// </summary>
public sealed class SavedAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }

    /// <summary>DPAPI-блоб в base64. Значение cookie — без префикса ".ROBLOSECURITY=".</summary>
    public string EncryptedCookie { get; set; } = string.Empty;

    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastUsedAt { get; set; }

    [JsonIgnore]
    public string Subtitle => DisplayName.Length > 0 && DisplayName != Username
        ? $"@{Username} · {DisplayName}"
        : $"@{Username}";
}