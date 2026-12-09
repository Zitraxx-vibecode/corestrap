using Bloxstrap.ViewModels;
using Wpf.Ui.Common.Interfaces;
using Wpf.Ui.Controls;

namespace Bloxstrap.UI.Elements.Settings.Pages;

public partial class AccountsPage : INavigableView<AccountsViewModel>
{
    public AccountsViewModel ViewModel { get; }

    public AccountsPage()
    {
        ViewModel = new AccountsViewModel();
        DataContext = ViewModel;
        InitializeComponent();
    }
}