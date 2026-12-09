using System.Security.Cryptography;
using System.Text;

namespace Bloxstrap.Accounts;

public sealed class DpapiSecretProtector : ISecretProtector
{
    // версия в префиксе — чтобы потом можно было мигрировать на другой провайдер/ключ
    private const string Prefix = "dpapi:v1:";

    // app-specific entropy: чужое приложение не расшифрует блоб "в один вызов"
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Voidstrap.Accounts.v1");

    public string Protect(string plaintext)
    {
        byte[] data = Encoding.UTF8.GetBytes(plaintext);
        try
        {
            byte[] cipher = ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);
            return Prefix + Convert.ToBase64String(cipher);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(data);
        }
    }

    public bool TryUnprotect(string blob, out string plaintext)
    {
        plaintext = string.Empty;
        if (string.IsNullOrEmpty(blob) || !blob.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        try
        {
            byte[] cipher = Convert.FromBase64String(blob[Prefix.Length..]);
            byte[] data = ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.CurrentUser);
            plaintext = Encoding.UTF8.GetString(data);
            CryptographicOperations.ZeroMemory(data);
            return true;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            // другой пользователь Windows, другая машина, повреждённый блоб
            return false;
        }
    }
}