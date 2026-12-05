using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class LoginWindow : Window
    {
        private readonly ConnectionSettings _settings = new ConnectionSettings();

        public LoginWindow()
        {
            InitializeComponent();
            DataContext = _settings;
            Opened += (s, e) => LoginBox.Focus();
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_settings.Login) || string.IsNullOrEmpty(PasswordBox.Text))
                {
                    await MessageBox.Show(this, "Введіть логін і пароль", "Вхід", MessageKind.Warning);
                    return;
                }
                var conn = new ServerConnection(_settings.Host, _settings.Port);
                var rows = conn.Send("LOGIN", _settings.Login.Trim(), PasswordBox.Text);
                ServerConnection.Current = conn;
                new MainWindow(User.FromRow(rows[0])).Show();
                Close();
            }
            catch (ServerException ex)
            {
                await MessageBox.Show(this, ex.Message, "Помилка входу", MessageKind.Error);
            }
            catch (Exception ex)
            {
                await MessageBox.Show(this, "Помилка: " + ex.Message, "Помилка", MessageKind.Error);
            }
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new RegisterWindow(new ServerConnection(_settings.Host, _settings.Port));
            if (await dlg.ShowDialog<bool>(this))
            {
                _settings.Login = dlg.Data.Login;
                PasswordBox.Focus();
            }
        }
    }
}
