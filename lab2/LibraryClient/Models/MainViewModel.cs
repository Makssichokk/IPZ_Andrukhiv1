using System.Collections.ObjectModel;

namespace LibraryClient.Models
{
    /// <summary>Модель головного вікна, до якої прив'язані елементи форми.</summary>
    public class MainViewModel : ObservableObject
    {
        private User _currentUser;
        private string _searchText = "";
        private string _selectedGenre = "Усі жанри";
        private bool _onlyAvailable;
        private Book _selectedBook;
        private string _status = "Готово";

        public ObservableCollection<Book> Books { get; } = new ObservableCollection<Book>();
        public ObservableCollection<string> Genres { get; } = new ObservableCollection<string>();

        public User CurrentUser { get { return _currentUser; } set { Set(ref _currentUser, value); } }
        public string SearchText { get { return _searchText; } set { Set(ref _searchText, value); } }
        public string SelectedGenre { get { return _selectedGenre; } set { Set(ref _selectedGenre, value); } }
        public bool OnlyAvailable { get { return _onlyAvailable; } set { Set(ref _onlyAvailable, value); } }
        public string Status { get { return _status; } set { Set(ref _status, value); } }

        public Book SelectedBook
        {
            get { return _selectedBook; }
            set { if (Set(ref _selectedBook, value)) OnPropertyChanged(nameof(HasSelection)); }
        }

        public bool HasSelection { get { return _selectedBook != null; } }
    }
}
