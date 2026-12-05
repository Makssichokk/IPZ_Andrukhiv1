namespace LibraryClient.Models
{
    public class ConnectionSettings : ObservableObject
    {
        private string _host = "127.0.0.1";
        private int _port = 8888;
        private string _login = "";

        public string Host { get { return _host; } set { Set(ref _host, value); } }
        public int Port { get { return _port; } set { Set(ref _port, value); } }
        public string Login { get { return _login; } set { Set(ref _login, value); } }
    }
}
