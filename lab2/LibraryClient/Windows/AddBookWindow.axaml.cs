using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class AddBookWindow : Window
    {
        private readonly User _user;
        private readonly Book _book = new Book { Year = DateTime.Today.Year, TotalCopies = 1 };

        public AddBookWindow()
        {
            InitializeComponent();
            DataContext = _book;
        }

        public AddBookWindow(User user) : this()
        {
            _user = user;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_book.Title) || string.IsNullOrWhiteSpace(_book.Author))
                    throw new ArgumentException("Назва та автор є обов'язковими");
                if (string.IsNullOrWhiteSpace(_book.Genre)) _book.Genre = "Інше";
                ServerConnection.Current.Send("ADDBOOK", _user.Id, _book.Title, _book.Author, _book.Genre,
                                              _book.Year, _book.Isbn ?? "", _book.TotalCopies);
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
