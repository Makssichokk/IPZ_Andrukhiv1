namespace LibraryClient.Models
{
    public class Order : ObservableObject
    {
        private int _id;
        private string _readerName;
        private string _bookTitle;
        private string _author;
        private string _orderDate;
        private string _dueDate;
        private string _status;

        public int Id { get { return _id; } set { Set(ref _id, value); } }
        public string ReaderName { get { return _readerName; } set { Set(ref _readerName, value); } }
        public string BookTitle { get { return _bookTitle; } set { Set(ref _bookTitle, value); } }
        public string Author { get { return _author; } set { Set(ref _author, value); } }
        public string OrderDate { get { return _orderDate; } set { Set(ref _orderDate, value); } }
        public string DueDate { get { return _dueDate; } set { Set(ref _dueDate, value); } }
        public string Status { get { return _status; } set { Set(ref _status, value); OnPropertyChanged(nameof(IsActive)); } }
        public bool IsActive { get { return Status == "Активне"; } }

        public static Order FromRow(string[] r)
        {
            return new Order { Id = int.Parse(r[0]), ReaderName = r[1], BookTitle = r[2], Author = r[3],
                               OrderDate = r[4], DueDate = r[5], Status = r[6] };
        }
    }
}
