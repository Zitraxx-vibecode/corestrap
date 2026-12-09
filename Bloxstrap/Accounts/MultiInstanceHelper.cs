namespace Bloxstrap.Accounts;

internal static class MultiInstanceHelper
{
    private static Mutex? _singletonMutex;

    /// <summary>
    /// Клиент проверяет именованный мьютекс ROBLOX_singletonMutex
    /// Удержание дескриптора позволяет открыть вторую копию.
    /// </summary>
    public static void EnsureSingletonMutexHeld()
        => _singletonMutex ??= new Mutex(true, "ROBLOX_singletonMutex", out _);
}