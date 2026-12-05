using System;
using System.Collections.Generic;
using System.Linq;

namespace LibraryServer
{
    /// <summary>Розбір команд клієнта та виклик відповідних методів БД (API сервера).</summary>
    public class RequestProcessor
    {
        private readonly Database _db;

        public RequestProcessor(Database db) { _db = db; }

        public string Process(string line, string clientIp)
        {
            if (string.IsNullOrWhiteSpace(line)) return Protocol.Err("Порожній запит");
            var p = line.Split(Protocol.Sep);
            string cmd = p[0].Trim().ToUpperInvariant();
            string response;
            try
            {
                response = Execute(cmd, p);
            }
            catch (FormatException) { response = Protocol.Err("Невірний формат параметрів"); }
            catch (IndexOutOfRangeException) { response = Protocol.Err("Недостатньо параметрів для команди " + cmd); }
            catch (InvalidOperationException ex) { response = Protocol.Err(ex.Message); }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] " + ex);
                response = Protocol.Err("Внутрішня помилка сервера");
            }
            _db.Log(clientIp, cmd, response.StartsWith("OK") ? "OK" : "ERR");
            return response;
        }

        private static string Arg(string[] p, int i) { return p[i].Trim(); }
        private static int IntArg(string[] p, int i) { return int.Parse(p[i].Trim()); }

        private string Execute(string cmd, string[] p)
        {
            switch (cmd)
            {
                case "PING":
                    return Protocol.Ok("PONG", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                case "LOGIN":
                {
                    var u = _db.Login(Arg(p, 1), Arg(p, 2));
                    return u == null ? Protocol.Err("Невірний логін або пароль") : Protocol.Ok(u.ToRow());
                }
                case "REGISTER":
                {
                    string login = Arg(p, 1), pass = Arg(p, 2), name = Arg(p, 3);
                    if (login.Length < 3) return Protocol.Err("Логін має містити щонайменше 3 символи");
                    if (pass.Length < 6) return Protocol.Err("Пароль має містити щонайменше 6 символів");
                    if (name.Length == 0) return Protocol.Err("Вкажіть ПІБ");
                    return Protocol.Ok(_db.Register(login, pass, name).ToRow());
                }
                case "GENRES":
                    return Protocol.Ok(_db.GetGenres().Select(g => new[] { g }).ToList());

                case "SEARCH":
                {
                    string text = p.Length > 1 ? p[1].Trim() : "";
                    string genre = p.Length > 2 ? p[2].Trim() : "";
                    bool only = p.Length > 3 && p[3].Trim() == "1";
                    return Protocol.Ok(_db.SearchBooks(text, genre, only).Select(b => b.ToRow()).ToList());
                }
                case "BOOK":
                {
                    var b = _db.GetBook(IntArg(p, 1));
                    return b == null ? Protocol.Err("Книгу не знайдено") : Protocol.Ok(b.ToRow());
                }
                case "ORDER":
                {
                    int days = IntArg(p, 3);
                    if (days < 1 || days > 60) return Protocol.Err("Термін видачі має бути від 1 до 60 днів");
                    int id = _db.CreateOrder(IntArg(p, 1), IntArg(p, 2), days);
                    return Protocol.Ok(id.ToString());
                }
                case "MYORDERS":
                    return Protocol.Ok(_db.GetOrders(IntArg(p, 1)).Select(o => o.ToRow()).ToList());

                case "CANCEL":
                    _db.CloseOrder(IntArg(p, 2), IntArg(p, 1), OrderStatus.Cancelled);
                    return Protocol.Ok("CANCELLED");

                // ---- Команди бібліотекаря ----
                case "ALLORDERS":
                    RequireLibrarian(IntArg(p, 1));
                    return Protocol.Ok(_db.GetOrders(null).Select(o => o.ToRow()).ToList());

                case "RETURN":
                    RequireLibrarian(IntArg(p, 1));
                    _db.CloseOrder(IntArg(p, 2), null, OrderStatus.Returned);
                    return Protocol.Ok("RETURNED");

                case "ADDBOOK":
                {
                    RequireLibrarian(IntArg(p, 1));
                    var b = new Book
                    {
                        Title = Arg(p, 2), Author = Arg(p, 3), Genre = Arg(p, 4),
                        Year = IntArg(p, 5), Isbn = Arg(p, 6), TotalCopies = IntArg(p, 7)
                    };
                    if (b.Title.Length == 0 || b.Author.Length == 0) return Protocol.Err("Назва та автор обов'язкові");
                    if (b.TotalCopies < 1) return Protocol.Err("Кількість примірників має бути > 0");
                    return Protocol.Ok(_db.AddBook(b).ToString());
                }
                case "STATS":
                    return Protocol.Ok(_db.GetStats());

                default:
                    return Protocol.Err("Невідома команда: " + cmd);
            }
        }

        private void RequireLibrarian(int userId)
        {
            if (!_db.IsLibrarian(userId)) throw new InvalidOperationException("Доступ заборонено: потрібні права бібліотекаря");
        }
    }
}
