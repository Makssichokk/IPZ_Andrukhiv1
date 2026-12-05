using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class OrderWindow : Window
    {
        private readonly Book _book;
        private readonly User _user;
        public int OrderId { get; private set; }

        public OrderWindow()
        {
            InitializeComponent();
            DaysBox.SelectionChanged += (s, e) => UpdateDue();
            UpdateDue();
        }

        public OrderWindow(Book book, User user) : this()
        {
            _book = book;
            _user = user;
            DataContext = book;
        }

        private int SelectedDays
        {
            get
            {
                var item = DaysBox.SelectedItem as ComboBoxItem;
                return item == null ? 14 : int.Parse(item.Tag.ToString());
            }
        }

        private void UpdateDue()
        {
            DueText.Text = "Повернути до: " + DateTime.Today.AddDays(SelectedDays).ToString("dd.MM.yyyy");
        }

        private async void Confirm_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var rows = ServerConnection.Current.Send("ORDER", _user.Id, _book.Id, SelectedDays);
                OrderId = int.Parse(rows[0][0]);
                await MessageBox.Show(this, "Замовлення №" + OrderId + " оформлено.\nЗаберіть книгу на абонементі.", "Успіх");
                Close(true);
            }
            catch (ServerException ex)
            {
                await MessageBox.Show(this, ex.Message, "Не вдалося замовити", MessageKind.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { Close(false); }
    }
}
