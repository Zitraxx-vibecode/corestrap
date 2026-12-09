using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Bloxstrap.Accounts;
using Bloxstrap.UI;
using Bloxstrap.UI.Elements;

namespace Bloxstrap.ViewModels;

public sealed class AccountsViewModel : INotifyPropertyChanged
{
    private readonly AccountStore _store = AccountStore.Instance;
    private readonly RobloxAuthService _auth = new();
    private readonly AccountLauncher _launcher;

    public ObservableCollection<SavedAccount> Accounts { get; } = new();

    public ICommand LaunchSelectedCommand { get; }
    public ICommand AddAccountCommand { get; } // Вход через WebView2
    public ICommand AddAccountFromClipboardCommand { get; } // Вход через буфер обмена
    public ICommand RemoveAccountCommand { get; }

    private SavedAccount? _selectedAccount;
    public SavedAccount? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            _selectedAccount = value;
            OnPropertyChanged(nameof(SelectedAccount));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public AccountsViewModel()
    {
        _launcher = new AccountLauncher(_auth);
        _store.Load();
        foreach (var a in _store.Accounts)
            Accounts.Add(a);

        LaunchSelectedCommand = new AsyncRelayCommand(
            p => LaunchAsync(p as SavedAccount ?? SelectedAccount),
            p => (p as SavedAccount ?? SelectedAccount) is not null);

        AddAccountCommand = new AsyncRelayCommand(p => AddAccountAsync());
        AddAccountFromClipboardCommand = new AsyncRelayCommand(p => AddAccountFromClipboardAsync());

        RemoveAccountCommand = new RelayCommand(p =>
        {
            if (p is not SavedAccount account) return;
            _store.Remove(account.Id);
            Accounts.Remove(account);
        });
    }

    // Способ 1: Окно с браузером
    private async Task AddAccountAsync()
    {
        var loginWindow = new LoginWindow();

        if (loginWindow.ShowDialog() == true && !string.IsNullOrEmpty(loginWindow.ExtractedCookie))
        {
            await SaveAccountWithCookie(loginWindow.ExtractedCookie);
        }
    }

    // Способ 2: Из буфера обмена
    private async Task AddAccountFromClipboardAsync()
    {
        string? clipboardText = Clipboard.GetText();

        if (string.IsNullOrWhiteSpace(clipboardText))
        {
            Frontend.ShowMessageBox("Буфер обмена пуст! Скопируйте значение .ROBLOSECURITY куки и нажмите кнопку снова.", MessageBoxImage.Warning);
            return;
        }

        string cookie = clipboardText.Replace(".ROBLOSECURITY=", "").Trim();
        await SaveAccountWithCookie(cookie);
    }

    // Общий метод для сохранения
    private async Task SaveAccountWithCookie(string cookie)
    {
        var user = await _auth.GetAuthenticatedUserAsync(cookie);
        if (user is null)
        {
            Frontend.ShowMessageBox("Невалидная куки. Убедитесь, что сессия активна.", MessageBoxImage.Error);
            return;
        }

        var newAcc = _store.Upsert(cookie, user.Id, user.Name, user.DisplayName);

        if (!Accounts.Any(a => a.Id == newAcc.Id))
            Accounts.Add(newAcc);

        Frontend.ShowMessageBox($"Аккаунт {user.Name} успешно добавлен!", MessageBoxImage.Information);
    }

    private async Task LaunchAsync(SavedAccount? account)
    {
        if (account is null) return;

        string? cookie = _store.GetCookie(account);
        if (cookie is null)
        {
            Frontend.ShowMessageBox("Не удалось расшифровать сохраненную сессию. Добавьте аккаунт заново.", MessageBoxImage.Error);
            return;
        }

        var user = await _auth.GetAuthenticatedUserAsync(cookie);
        if (user is null)
        {
            Frontend.ShowMessageBox("Сессия истекла — нужен повторный вход.", MessageBoxImage.Warning);
            return;
        }

        account.Username = user.Name;
        account.DisplayName = user.DisplayName;

        if (App.Settings.Prop.MultiInstanceEnabled)
            MultiInstanceHelper.EnsureSingletonMutexHeld();

        await _launcher.LaunchAsync(cookie);
        _store.MarkUsed(account.Id);

        App.Settings.Prop.LastAccountId = account.Id;
        App.Settings.Save();

        App.Logger?.WriteLine("Accounts::Launch", $"Launched as {user.Name} ({user.Id})");
    }
}