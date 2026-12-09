using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace Bloxstrap.UI.Elements
{
    public partial class LoginWindow : Window
    {
        public string? ExtractedCookie { get; private set; }

        public LoginWindow()
        {
            InitializeComponent();
            Loaded += LoginWindow_Loaded;
        }

        private async void LoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await WebView.EnsureCoreWebView2Async();
            WebView.Source = new Uri("https://www.roblox.com/login");

            // Слушаем, когда страница загрузится
            WebView.NavigationCompleted += async (s, args) =>
            {
                // Если мы на главной странице (значит, вход выполнен)
                if (WebView.Source.ToString().Contains("roblox.com/home") || WebView.Source.ToString().Contains("roblox.com/discover"))
                {
                    var cookies = await WebView.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
                    foreach (var cookie in cookies)
                    {
                        if (cookie.Name == ".ROBLOSECURITY")
                        {
                            ExtractedCookie = cookie.Value;
                            DialogResult = true; // Закрываем окно с успехом
                            Close();
                            return;
                        }
                    }
                }
            };
        }
    }
}