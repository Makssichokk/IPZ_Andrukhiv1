using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LibraryClient.Models;
using LibraryClient.Services;

namespace LibraryClient.Windows
{
    public partial class MainWindow : Window
    {
        private const string AllGenres = "Усі жанри";
        private readonly MainViewModel _vm = new MainViewModel();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
        }

        public MainWindow(User user) : this()
        {
            _vm.CurrentUser = user;
            Opened += async (s, e) =>
            {
                await LoadGenres();
                await Search();
            };
        }

        private async System.Threading.Tasks.Task LoadGenres()
        {
            try
            {
                _vm.Genres.Clear();
                _vm.Genres.Add(AllGenres);
                foreach (var r in ServerConnection.Current.Send("GENRES")) _vm.Genres.Add(r[0]);
                _vm.SelectedGenre = AllGenres;
            }
            catch (ServerException ex) { await MessageBox.Show(this, ex.Message, "Помилка", MessageKind.Error); }
        }

        private async System.Threading.Tasks.Task Search()
        {
            try
            {
                int? keepId = _vm.SelectedBook?.Id;
                string genre = _vm.SelectedGenre == AllGenres ? "" : _vm.SelectedGenre;
                var rows = ServerConnection.Current.Send("SEARCH", _vm.SearchText ?? "", genre ?? "", _vm.OnlyAvailable ? 1 : 0);
                _vm.Books.Clear();
                foreach (var r in rows) _vm.Books.Add(Book.FromRow(r));
                _vm.SelectedBook = _vm.Books.FirstOrDefault(b => b.Id == keepId) ?? _vm.Books.FirstOrDefault();
                _vm.Status = "Знайдено книг: " + _vm.Books.Count;
            }
            catch (ServerException ex)
            {
                _vm.Status = "Помилка: " + ex.Message;
                await MessageBox.Show(this, ex.Message, "Помилка", MessageKind.Error);
            }
        }

        private async void Search_Click(object sender, RoutedEventArgs e) { await Search(); }

        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) await Search();
        }

        private void Grid_DoubleTapped(object sender, TappedEventArgs e)
        {
            if (_vm.SelectedBook != null && _vm.SelectedBook.IsAvailable) Order_Click(sender, e);
        }

        private async void Order_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedBook == null) return;
            var dlg = new OrderWindow(_vm.SelectedBook, _vm.CurrentUser);
            if (await dlg.ShowDialog<bool>(this))
            {
                await Search();
                _vm.Status = "Замовлення №" + dlg.OrderId + " оформлено";
            }
        }

        private async void MyOrders_Click(object sender, RoutedEventArgs e)
        {
            await new MyOrdersWindow(_vm.CurrentUser).ShowDialog(this);
            await Search();
        }

        private async void AddBook_Click(object sender, RoutedEventArgs e)
        {
            if (await new AddBookWindow(_vm.CurrentUser).ShowDialog<bool>(this))
            {
                await LoadGenres();
                await Search();
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}
