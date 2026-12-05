using System;
using System.Text;

namespace LibraryServer
{
    internal class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            int port = Protocol.DefaultPort;
            string dbFile = "library.db";
            if (args.Length > 0) int.TryParse(args[0], out port);
            if (args.Length > 1) dbFile = args[1];

            Console.WriteLine("=== Сервер системи пошуку та замовлення книг ===");
            try
            {
                var db = new Database(dbFile);
                db.Initialize();
                TcpServer.Log("База даних SQLite готова: " + db.DbPath);
                var server = new TcpServer(port, new RequestProcessor(db));
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; server.Stop(); };
                server.Start();
                TcpServer.Log("Сервер зупинено");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Критична помилка: " + ex.Message);
                return 1;
            }
            return 0;
        }
    }
}
