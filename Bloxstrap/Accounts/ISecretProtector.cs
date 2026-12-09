namespace Bloxstrap.Accounts;

public interface ISecretProtector
{
    string Protect(string plaintext);
    bool TryUnprotect(string blob, out string plaintext);
}