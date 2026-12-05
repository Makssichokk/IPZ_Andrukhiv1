namespace LibraryClient.Models
{
    public class User : ObservableObject
    {
        private int _id;
        private string _login;
        private string _fullName;
        private string _role;

        public int Id { get { return _id; } set { Set(ref _id, value); } }
        public string Login { get { return _login; } set { Set(ref _login, value); } }
        public string FullName { get { return _fullName; } set { Set(ref _fullName, value); } }
        public string Role { get { return _role; } set { Set(ref _role, value); OnPropertyChanged(nameof(IsLibrarian)); } }
        public bool IsLibrarian { get { return Role == "librarian"; } }

        public static User FromRow(string[] r)
        {
            return new User { Id = int.Parse(r[0]), Login = r[1], FullName = r[2], Role = r[3] };
        }
    }
}
