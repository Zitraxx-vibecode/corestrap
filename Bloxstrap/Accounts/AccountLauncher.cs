using System.Diagnostics;
using System.Text;

namespace Bloxstrap.Accounts;

public sealed class AccountLauncher(RobloxAuthService auth)
{
    /// <summary>
    /// Запуск клиента под нужным аккаунтом. URI отдаётся обработчику протокола roblox-player,
    /// поэтому дальше работает штатный Bootstrapper: моды, FastFlags, скины, Watcher.
    /// </summary>
    public async Task LaunchAsync(string cookie, CancellationToken ct = default)
    {
        string ticket = await auth.GetAuthenticationTicketAsync(cookie, ct);

        var sb = new StringBuilder("roblox-player:1+launchmode:play");
        sb.Append("+gameinfo:").Append(ticket);                                  // сам ticket
        sb.Append("+launchtime:").Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        sb.Append("+browsertrackerid:").Append(Guid.NewGuid().ToString("N"));
        sb.Append("+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp");

        Process.Start(new ProcessStartInfo
        {
            FileName = sb.ToString(),
            UseShellExecute = true // обязательно: URI уходит обработчику протокола
        });
    }
}