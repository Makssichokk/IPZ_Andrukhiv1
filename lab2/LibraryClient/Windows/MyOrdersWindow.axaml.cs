using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class MyOrdersWindow : Window
    {
        private readonly User _user;
        private readonly ObservableCollection<Order> _orders = new ObservableCollection<Order>();

        public MyOrdersWindow()
        {
            InitializeComponent();
            DataContext = _orders;
        }

        public MyOrdersWindow(User user) : this()
        {
            _user = user;
            if (user.IsLibrarian)
            {
                Header.Text = "Усі замовлення читачів";
                OrdersGrid.Columns[1].IsVisible = true;   // колонка «Читач»
                ReturnButton.IsVisible = true;
                CancelButton.IsVisible = false;
            }
            Opened += async (s, e) => await Load();
        }

        private async Task Load()
        {
            try
            {
                _orders.Clear();
                var rows = _user.IsLibrarian
                    ? ServerConnection.Current.Send("ALLORDERS", _user.Id)
                    : ServerConnection.Current.Send("MYORDERS", _user.Id);
                foreach (var r in rows) _orders.Add(Order.FromRow(r));
            }
            catch (ServerException ex)
            {
                await MessageBox.Show(this, ex.Message, "Помилка", MessageKind.Error);
            }
        }

        private async Task<Order> Selected()
        {
            var o = OrdersGrid.SelectedItem as Order;
            if (o == null) { await MessageBox.Show(this, "Оберіть замовлення у таблиці", "Замовлення"); return null; }
            if (!o.IsActive) { await MessageBox.Show(this, "Замовлення вже закрите", "Замовлення"); return null; }
            return o;
        }

        private async void Cancel_Click(object sender, RoutedEventArgs e)
        {
            var o = await Selected();
            if (o == null) return;
            if (!await MessageBox.Show(this, "Скасувати замовлення «" + o.BookTitle + "»?", "Підтвердження",
                                       MessageKind.Question, true)) return;
            try { ServerConnection.Current.Send("CANCEL", _user.Id, o.Id); await Load(); }
            catch (ServerException ex) { await MessageBox.Show(this, ex.Message, "Помилка", MessageKind.Error); }
        }

        private async void Return_Click(object sender, RoutedEventArgs e)
        {
            var o = await Selected();
            if (o == null) return;
            try { ServerConnection.Current.Send("RETURN", _user.Id, o.Id); await Load(); }
            catch (ServerException ex) { await MessageBox.Show(this, ex.Message, "Помилка", MessageKind.Error); }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e) { await Load(); }
        private void Close_Click(object sender, RoutedEventArgs e) { Close(); }
    }
}
