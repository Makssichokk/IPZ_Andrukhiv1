namespace LibraryClient.Models
{
    public class Book : ObservableObject
    {
        private int _id;
        private string _title;
        private string _author;
        private string _genre;
        private int _year;
        private string _isbn;
        private int _totalCopies;
        private int _availableCopies;

        public int Id { get { return _id; } set { Set(ref _id, value); } }
        public string Title { get { return _title; } set { Set(ref _title, value); } }
        public string Author { get { return _author; } set { Set(ref _author, value); } }
        public string Genre { get { return _genre; } set { Set(ref _genre, value); } }
        public int Year { get { return _year; } set { Set(ref _year, value); } }
        public string Isbn { get { return _isbn; } set { Set(ref _isbn, value); } }
        public int TotalCopies { get { return _totalCopies; } set { Set(ref _totalCopies, value); } }

        public int AvailableCopies
        {
            get { return _availableCopies; }
            set
            {
                if (Set(ref _availableCopies, value))
                {
                    OnPropertyChanged(nameof(IsAvailable));
                    OnPropertyChanged(nameof(AvailabilityText));
                }
            }
        }

        public bool IsAvailable { get { return AvailableCopies > 0; } }
        public string GenreYear { get { return Genre + ", " + Year; } }
        public string AvailabilityText
        {
            get { return IsAvailable ? "В наявності: " + AvailableCopies + " з " + TotalCopies : "Немає в наявності"; }
        }

        public static Book FromRow(string[] r)
        {
            return new Book
            {
                Id = int.Parse(r[0]), Title = r[1], Author = r[2], Genre = r[3], Year = int.Parse(r[4]),
                Isbn = r[5], TotalCopies = int.Parse(r[6]), AvailableCopies = int.Parse(r[7])
            };
        }
    }
}
