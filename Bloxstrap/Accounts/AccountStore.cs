using System.Text.Json;

namespace Bloxstrap.Accounts;

public sealed class AccountStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly ISecretProtector _protector;
    private readonly List<SavedAccount> _accounts = new();

    public static AccountStore Instance { get; } = new(new DpapiSecretProtector());

    private AccountStore(ISecretProtector protector) => _protector = protector;

    // Paths.Base у Bloxstrap = папка установки бутстраппера (рядом с Settings.json)
    private static string FilePath => Path.Combine(Paths.Base, "Accounts.json");

    public IReadOnlyList<SavedAccount> Accounts => _accounts;

    public void Load()
    {
        _accounts.Clear();
        if (!File.Exists(FilePath)) return;

        try
        {
            var loaded = JsonSerializer.Deserialize<List<SavedAccount>>(File.ReadAllText(FilePath), JsonOptions);
            if (loaded is not null) _accounts.AddRange(loaded);
        }
        catch (JsonException)
        {
            // битый файл не должен валить бутстраппер
            File.Move(FilePath, FilePath + ".corrupt", overwrite: true);
        }
    }

    private void Save()
    {
        Directory.CreateDirectory(Paths.Base);
        string tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_accounts, JsonOptions));

        // атомарная замена, чтобы не потерять аккаунты при падении/выключении
        if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
        else File.Move(tmp, FilePath);
    }

    /// <summary>Добавляет новый аккаунт или обновляет cookie у существующего (по UserId).</summary>
    public SavedAccount Upsert(string cookie, long userId, string username, string displayName)
    {
        var account = _accounts.FirstOrDefault(x => x.UserId == userId);
        if (account is null)
        {
            account = new SavedAccount { UserId = userId };
            _accounts.Add(account);
        }

        account.Username = username;
        account.DisplayName = displayName;
        account.EncryptedCookie = _protector.Protect(cookie);
        Save();
        return account;
    }

    public void MarkUsed(string id)
    {
        var account = _accounts.FirstOrDefault(x => x.Id == id);
        if (account is null) return;
        account.LastUsedAt = DateTimeOffset.UtcNow;
        Save();
    }

    public void Remove(string id)
    {
        if (_accounts.RemoveAll(x => x.Id == id) > 0) Save();
    }

    public string? GetCookie(SavedAccount account)
        => _protector.TryUnprotect(account.EncryptedCookie, out string cookie) ? cookie : null;
}