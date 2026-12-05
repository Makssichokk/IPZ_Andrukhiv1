using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace LibraryTests
{
    /// <summary>
    /// Автоматизовані інтеграційні тести системи (сервер має бути запущений).
    /// Кожен тест надсилає запит по TCP і перевіряє відповідь.
    /// </summary>
    internal class Program
    {
        private static string _host = "127.0.0.1";
        private static int _port = 8888;
        private static int _passed, _failed;

        private class Resp
        {
            public bool Ok;
            public string Error;
            public List<string[]> Rows = new List<string[]>();
        }

        private static Resp Send(string cmd, params object[] args)
        {
            var sb = new StringBuilder(cmd);
            foreach (var a in args) sb.Append('\t').Append(a);
            using (var c = new TcpClient(_host, _port))
            using (var s = c.GetStream())
            using (var r = new StreamReader(s, new UTF8Encoding(false)))
            using (var w = new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
            {
                w.WriteLine(sb.ToString());
                var h = r.ReadLine().Split('\t');
                var resp = new Resp { Ok = h[0] == "OK" };
                if (!resp.Ok) { resp.Error = h.Length > 1 ? h[1] : ""; return resp; }
                int n = int.Parse(h[1]);
                for (int i = 0; i < n; i++) resp.Rows.Add(r.ReadLine().Split('\t'));
                w.WriteLine("QUIT");
                return resp;
            }
        }

        private static void Test(string name, Func<bool> body)
        {
            bool ok;
            string info = "";
            try { ok = body(); }
            catch (Exception ex) { ok = false; info = " (" + ex.Message + ")"; }
            if (ok) _passed++; else _failed++;
            Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write(ok ? "[PASS] " : "[FAIL] ");
            Console.ResetColor();
            Console.WriteLine(name + info);
        }

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length > 0) _host = args[0];
            if (args.Length > 1) int.TryParse(args[1], out _port);
            Console.WriteLine("=== Тестування системи «Бібліотека» (" + _host + ":" + _port + ") ===\n");

            string login = "test" + DateTime.Now.ToString("HHmmssfff");
            int userId = 0, bookId = 0, orderId = 0, available = 0;

            Test("T01 З'єднання з сервером (PING)", () => Send("PING").Rows[0][0] == "PONG");
            Test("T02 Реєстрація нового читача", () =>
            {
                var r = Send("REGISTER", login, "secret1", "Тестовий Читач");
                if (r.Ok) userId = int.Parse(r.Rows[0][0]);
                return r.Ok && userId > 0;
            });
            Test("T03 Повторна реєстрація з тим самим логіном відхиляється",
                 () => !Send("REGISTER", login, "secret1", "Дубль").Ok);
            Test("T04 Реєстрація з коротким паролем відхиляється",
                 () => !Send("REGISTER", login + "x", "123", "Хтось").Ok);
            Test("T05 Вхід з правильним паролем", () => Send("LOGIN", login, "secret1").Ok);
            Test("T06 Вхід з неправильним паролем відхиляється", () => !Send("LOGIN", login, "wrong").Ok);
            Test("T07 Пошук за частиною назви «Кобзар»", () =>
            {
                var r = Send("SEARCH", "Кобзар", "", 0);
                if (r.Ok && r.Rows.Count > 0) { bookId = int.Parse(r.Rows[0][0]); available = int.Parse(r.Rows[0][7]); }
                return r.Ok && r.Rows.Count == 1;
            });
            Test("T08 Фільтр за жанром «Програмування»", () =>
            {
                var r = Send("SEARCH", "", "Програмування", 0);
                return r.Ok && r.Rows.Count > 0 && r.Rows.TrueForAll(x => x[3] == "Програмування");
            });
            Test("T09 Фільтр «лише доступні» не повертає книг з 0 примірників",
                 () => Send("SEARCH", "", "", 1).Rows.TrueForAll(x => int.Parse(x[7]) > 0));
            Test("T10 Пошук неіснуючої книги повертає порожній список",
                 () => Send("SEARCH", "qwertyuiop", "", 0).Rows.Count == 0);
            Test("T11 Замовлення книги зменшує кількість доступних", () =>
            {
                var r = Send("ORDER", userId, bookId, 14);
                if (r.Ok) orderId = int.Parse(r.Rows[0][0]);
                return r.Ok && int.Parse(Send("BOOK", bookId).Rows[0][7]) == available - 1;
            });
            Test("T12 Повторне замовлення тієї ж книги відхиляється", () => !Send("ORDER", userId, bookId, 14).Ok);
            Test("T13 Замовлення книги без вільних примірників відхиляється", () =>
            {
                var r = Send("SEARCH", "Маленький принц", "", 0);
                return !Send("ORDER", userId, int.Parse(r.Rows[0][0]), 7).Ok;
            });
            Test("T14 Замовлення відображається у «Мої замовлення»", () =>
                Send("MYORDERS", userId).Rows.Exists(x => int.Parse(x[0]) == orderId && x[6] == "Активне"));
            Test("T15 Скасування замовлення повертає примірник", () =>
                Send("CANCEL", userId, orderId).Ok && int.Parse(Send("BOOK", bookId).Rows[0][7]) == available);
            Test("T16 Читач не має доступу до команд бібліотекаря", () => !Send("ALLORDERS", userId).Ok);
            Test("T17 Невідома команда повертає помилку", () => !Send("HACK").Ok);
            Test("T18 Некоректні параметри не «кладуть» сервер",
                 () => !Send("ORDER", "abc", "xyz", "q").Ok && Send("PING").Ok);

            Console.WriteLine("\nРезультат: пройдено " + _passed + ", не пройдено " + _failed + " з " + (_passed + _failed));
            return _failed == 0 ? 0 : 1;
        }
    }
}
