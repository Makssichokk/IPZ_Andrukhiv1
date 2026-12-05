using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace LibraryServer
{
    /// <summary>Доступ до БД SQLite через ADO.NET (Microsoft.Data.Sqlite).</summary>
    public class Database
    {
        public const int MaxActiveOrders = 5;
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";
        // SQLite допускає лише одного «записувача»; синхронізуємо записи між потоками клієнтів
        private static readonly object WriteLock = new object();
        private readonly string _cs;

        public string DbPath { get; }

        public Database(string path)
        {
            DbPath = System.IO.Path.GetFullPath(path);
            _cs = new SqliteConnectionStringBuilder { DataSource = DbPath, DefaultTimeout = 10 }.ToString();
        }

        private SqliteConnection Open()
        {
            var c = new SqliteConnection(_cs);
            c.Open();
            // Пошук без урахування регістру для кирилиці (вбудований LIKE працює лише з ASCII)
            c.CreateFunction("ulower", (string s) => s == null ? null : s.ToLowerInvariant());
            using (var p = c.CreateCommand())
            {
                p.CommandText = "PRAGMA foreign_keys = ON;";
                p.ExecuteNonQuery();
            }
            return c;
        }

        private static SqliteCommand Cmd(SqliteConnection c, string sql, SqliteTransaction tx, params object[] nameValue)
        {
            var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            cmd.Transaction = tx;
            for (int i = 0; i + 1 < nameValue.Length; i += 2)
                cmd.Parameters.AddWithValue((string)nameValue[i], nameValue[i + 1] ?? DBNull.Value);
            return cmd;
        }

        private static int ToInt(object o) { return Convert.ToInt32(o); }
        private static string Now() { return DateTime.Now.ToString(DateFormat); }

        public static string Hash(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""));
                var sb = new StringBuilder();
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ---------------- Ініціалізація ----------------
        public void Initialize()
        {
            using (var c = Open())
            {
                Cmd(c, "PRAGMA journal_mode = WAL;", null).ExecuteNonQuery();
                Cmd(c, Schema, null).ExecuteNonQuery();
                if (ToInt(Cmd(c, "SELECT COUNT(*) FROM Users", null).ExecuteScalar()) == 0)
                {
                    Cmd(c, "INSERT INTO Users(Login,PasswordHash,FullName,Role,CreatedAt) VALUES(@l,@p,@f,'librarian',@d)", null,
                        "@l", "admin", "@p", Hash("admin123"), "@f", "Бібліотекар Олена Петрівна", "@d", Now()).ExecuteNonQuery();
                    Cmd(c, "INSERT INTO Users(Login,PasswordHash,FullName,Role,CreatedAt) VALUES(@l,@p,@f,'reader',@d)", null,
                        "@l", "reader", "@p", Hash("reader123"), "@f", "Іваненко Іван Іванович", "@d", Now()).ExecuteNonQuery();
                }
                if (ToInt(Cmd(c, "SELECT COUNT(*) FROM Books", null).ExecuteScalar()) == 0)
                    Cmd(c, SeedBooks, null).ExecuteNonQuery();
            }
        }

        private const string Schema = @"
CREATE TABLE IF NOT EXISTS Users(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Login TEXT NOT NULL UNIQUE,
  PasswordHash TEXT NOT NULL,
  FullName TEXT NOT NULL,
  Role TEXT NOT NULL DEFAULT 'reader',
  CreatedAt TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS Books(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Title TEXT NOT NULL,
  Author TEXT NOT NULL,
  Genre TEXT NOT NULL,
  Year INTEGER NOT NULL,
  Isbn TEXT,
  TotalCopies INTEGER NOT NULL,
  AvailableCopies INTEGER NOT NULL CHECK (AvailableCopies >= 0));
CREATE TABLE IF NOT EXISTS Orders(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  UserId INTEGER NOT NULL REFERENCES Users(Id),
  BookId INTEGER NOT NULL REFERENCES Books(Id),
  OrderDate TEXT NOT NULL,
  DueDate TEXT NOT NULL,
  Status TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS RequestLog(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  ClientIp TEXT NOT NULL,
  Command TEXT NOT NULL,
  Result TEXT NOT NULL,
  LoggedAt TEXT NOT NULL);";

        private const string SeedBooks = @"
INSERT INTO Books(Title,Author,Genre,Year,Isbn,TotalCopies,AvailableCopies) VALUES
('Кобзар','Тарас Шевченко','Поезія',1840,'978-966-03-1',5,5),
('Тіні забутих предків','Михайло Коцюбинський','Проза',1911,'978-966-03-2',3,3),
('Лісова пісня','Леся Українка','Драма',1911,'978-966-03-3',4,4),
('Захар Беркут','Іван Франко','Проза',1883,'978-966-03-4',2,2),
('Місто','Валер''ян Підмогильний','Проза',1928,'978-966-03-5',3,3),
('Чистий код','Роберт Мартін','Програмування',2008,'978-0132350884',4,4),
('Патерни проєктування','Е. Гамма та ін.','Програмування',1994,'978-0201633610',2,2),
('CLR via C#','Джеффрі Ріхтер','Програмування',2012,'978-0735667457',3,3),
('Learning UML 2.0','Kim Hamilton, Russ Miles','Програмування',2006,'978-0596009823',2,2),
('Алгоритми. Побудова і аналіз','Т. Кормен та ін.','Програмування',2009,'978-0262033848',3,3),
('Мистецтво війни','Сунь-цзи','Філософія',-500,'978-966-14-1',1,1),
('1984','Джордж Орвелл','Роман',1949,'978-966-14-2',3,3),
('Гаррі Поттер і філософський камінь','Джоан Роулінг','Фентезі',1997,'978-966-7047-1',6,6),
('Маленький принц','Антуан де Сент-Екзюпері','Казка',1943,'978-966-14-3',4,0);";

        // ---------------- Користувачі ----------------
        public User Login(string login, string password)
        {
            using (var c = Open())
            using (var r = Cmd(c, "SELECT Id,Login,FullName,Role FROM Users WHERE Login=@l AND PasswordHash=@p", null,
                               "@l", login, "@p", Hash(password)).ExecuteReader())
            {
                if (!r.Read()) return null;
                return new User { Id = r.GetInt32(0), Login = r.GetString(1), FullName = r.GetString(2), Role = r.GetString(3) };
            }
        }

        public User Register(string login, string password, string fullName)
        {
            lock (WriteLock)
            using (var c = Open())
            {
                if (ToInt(Cmd(c, "SELECT COUNT(*) FROM Users WHERE Login=@l", null, "@l", login).ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Користувач з таким логіном вже існує");
                int id = ToInt(Cmd(c, "INSERT INTO Users(Login,PasswordHash,FullName,Role,CreatedAt) VALUES(@l,@p,@f,'reader',@d); " +
                                      "SELECT last_insert_rowid();", null,
                                   "@l", login, "@p", Hash(password), "@f", fullName, "@d", Now()).ExecuteScalar());
                return new User { Id = id, Login = login, FullName = fullName, Role = "reader" };
            }
        }

        public bool IsLibrarian(int userId)
        {
            using (var c = Open())
                return Cmd(c, "SELECT Role FROM Users WHERE Id=@u", null, "@u", userId).ExecuteScalar() as string == "librarian";
        }

        // ---------------- Книги ----------------
        private static Book ReadBook(SqliteDataReader r)
        {
            return new Book
            {
                Id = r.GetInt32(0), Title = r.GetString(1), Author = r.GetString(2), Genre = r.GetString(3),
                Year = r.GetInt32(4), Isbn = r.IsDBNull(5) ? "" : r.GetString(5),
                TotalCopies = r.GetInt32(6), AvailableCopies = r.GetInt32(7)
            };
        }

        private const string BookColumns = "SELECT Id,Title,Author,Genre,Year,Isbn,TotalCopies,AvailableCopies FROM Books ";

        public List<Book> SearchBooks(string text, string genre, bool onlyAvailable)
        {
            var list = new List<Book>();
            string sql = BookColumns +
                         "WHERE (@t='' OR ulower(Title) LIKE '%'||ulower(@t)||'%' OR ulower(Author) LIKE '%'||ulower(@t)||'%' " +
                         "OR Isbn LIKE '%'||@t||'%') AND (@g='' OR Genre=@g) AND (@a=0 OR AvailableCopies>0) ORDER BY ulower(Title)";
            using (var c = Open())
            using (var r = Cmd(c, sql, null, "@t", text ?? "", "@g", genre ?? "", "@a", onlyAvailable ? 1 : 0).ExecuteReader())
                while (r.Read()) list.Add(ReadBook(r));
            return list;
        }

        public Book GetBook(int id)
        {
            using (var c = Open())
            using (var r = Cmd(c, BookColumns + "WHERE Id=@i", null, "@i", id).ExecuteReader())
                return r.Read() ? ReadBook(r) : null;
        }

        public List<string> GetGenres()
        {
            var list = new List<string>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT DISTINCT Genre FROM Books ORDER BY Genre", null).ExecuteReader())
                while (r.Read()) list.Add(r.GetString(0));
            return list;
        }

        public int AddBook(Book b)
        {
            lock (WriteLock)
            using (var c = Open())
                return ToInt(Cmd(c, "INSERT INTO Books(Title,Author,Genre,Year,Isbn,TotalCopies,AvailableCopies) " +
                                    "VALUES(@t,@a,@g,@y,@i,@n,@n); SELECT last_insert_rowid();", null,
                                 "@t", b.Title, "@a", b.Author, "@g", b.Genre, "@y", b.Year, "@i", b.Isbn, "@n", b.TotalCopies).ExecuteScalar());
        }

        // ---------------- Замовлення ----------------
        public int CreateOrder(int userId, int bookId, int days)
        {
            lock (WriteLock)
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                var avail = Cmd(c, "SELECT AvailableCopies FROM Books WHERE Id=@b", tx, "@b", bookId).ExecuteScalar();
                if (avail == null) throw new InvalidOperationException("Книгу не знайдено");
                if (ToInt(avail) <= 0) throw new InvalidOperationException("Немає вільних примірників");
                if (ToInt(Cmd(c, "SELECT COUNT(*) FROM Orders WHERE UserId=@u AND BookId=@b AND Status=@s", tx,
                              "@u", userId, "@b", bookId, "@s", OrderStatus.Active).ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Ви вже замовили цю книгу");
                if (ToInt(Cmd(c, "SELECT COUNT(*) FROM Orders WHERE UserId=@u AND Status=@s", tx,
                              "@u", userId, "@s", OrderStatus.Active).ExecuteScalar()) >= MaxActiveOrders)
                    throw new InvalidOperationException("Перевищено ліміт активних замовлень (" + MaxActiveOrders + ")");

                Cmd(c, "UPDATE Books SET AvailableCopies=AvailableCopies-1 WHERE Id=@b", tx, "@b", bookId).ExecuteNonQuery();
                int id = ToInt(Cmd(c, "INSERT INTO Orders(UserId,BookId,OrderDate,DueDate,Status) VALUES(@u,@b,@o,@d,@s); " +
                                      "SELECT last_insert_rowid();", tx,
                                   "@u", userId, "@b", bookId, "@o", Now(),
                                   "@d", DateTime.Now.AddDays(days).ToString(DateFormat), "@s", OrderStatus.Active).ExecuteScalar());
                tx.Commit();
                return id;
            }
        }

        public List<Order> GetOrders(int? userId)
        {
            var list = new List<Order>();
            string sql = "SELECT o.Id,u.FullName,b.Title,b.Author,o.OrderDate,o.DueDate,o.Status FROM Orders o " +
                         "JOIN Users u ON u.Id=o.UserId JOIN Books b ON b.Id=o.BookId " +
                         "WHERE (@u IS NULL OR o.UserId=@u) ORDER BY o.Id DESC";
            using (var c = Open())
            using (var r = Cmd(c, sql, null, "@u", (object)userId).ExecuteReader())
                while (r.Read())
                    list.Add(new Order
                    {
                        Id = r.GetInt32(0), ReaderName = r.GetString(1), BookTitle = r.GetString(2), Author = r.GetString(3),
                        OrderDate = r.GetString(4).Substring(0, 10), DueDate = r.GetString(5).Substring(0, 10), Status = r.GetString(6)
                    });
            return list;
        }

        /// <summary>Закриває активне замовлення (скасування читачем або повернення книги).</summary>
        public void CloseOrder(int orderId, int? userId, string newStatus)
        {
            lock (WriteLock)
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                var bookId = Cmd(c, "SELECT BookId FROM Orders WHERE Id=@o AND Status=@s AND (@u IS NULL OR UserId=@u)", tx,
                                 "@o", orderId, "@s", OrderStatus.Active, "@u", (object)userId).ExecuteScalar();
                if (bookId == null) throw new InvalidOperationException("Активне замовлення не знайдено");
                Cmd(c, "UPDATE Orders SET Status=@n WHERE Id=@o", tx, "@n", newStatus, "@o", orderId).ExecuteNonQuery();
                Cmd(c, "UPDATE Books SET AvailableCopies=AvailableCopies+1 WHERE Id=@b", tx, "@b", ToInt(bookId)).ExecuteNonQuery();
                tx.Commit();
            }
        }

        public string[] GetStats()
        {
            using (var c = Open())
            {
                Func<string, string> s = q => Convert.ToString(Cmd(c, q, null).ExecuteScalar());
                return new[]
                {
                    s("SELECT COUNT(*) FROM Books"), s("SELECT IFNULL(SUM(TotalCopies),0) FROM Books"),
                    s("SELECT IFNULL(SUM(AvailableCopies),0) FROM Books"), s("SELECT COUNT(*) FROM Users"),
                    s("SELECT COUNT(*) FROM Orders WHERE Status='" + OrderStatus.Active + "'")
                };
            }
        }

        public void Log(string ip, string command, string result)
        {
            try
            {
                lock (WriteLock)
                using (var c = Open())
                    Cmd(c, "INSERT INTO RequestLog(ClientIp,Command,Result,LoggedAt) VALUES(@i,@c,@r,@d)", null,
                        "@i", ip, "@c", command.Length > 30 ? command.Substring(0, 30) : command, "@r", result, "@d", Now()).ExecuteNonQuery();
            }
            catch (Exception ex) { Console.WriteLine("[WARN] Не вдалося записати лог: " + ex.Message); }
        }
    }
}
