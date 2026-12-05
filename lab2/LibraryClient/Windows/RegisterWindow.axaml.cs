using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class RegisterWindow : Window
    {
        private readonly ServerConnection _conn;
        public User Data { get; } = new User();

        public RegisterWindow()
        {
            InitializeComponent();
            DataContext = Data;
        }

        public RegisterWindow(ServerConnection conn) : this()
        {
            _conn = conn;
        }

        private async void Ok_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Data.FullName) || string.IsNullOrWhiteSpace(Data.Login))
                    throw new ArgumentException("Заповніть усі поля");
                if ((Pass1.Text ?? "") != (Pass2.Text ?? ""))
                    throw new ArgumentException("Паролі не співпадають");
                _conn.Send("REGISTER", Data.Login.Trim(), Pass1.Text ?? "", Data.FullName.Trim());
                await MessageBox.Show(this, "Реєстрація успішна! Тепер увійдіть до системи.", "Реєстрація");
                Close(true);
            }
            catch (ArgumentException ex)
            {
                await MessageBox.Show(this, ex.Message, "Перевірка даних", MessageKind.Warning);
            }
            catch (ServerException ex)
            {
                await MessageBox.Show(this, ex.Message, "Помилка сервера", MessageKind.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { Close(false); }
    }
}
