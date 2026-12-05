using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace LibraryClient.Services
{
    public class ServerException : Exception
    {
        public ServerException(string message) : base(message) { }
    }

    /// <summary>Клієнт TCP: надсилає команду, отримує відповідь у форматі OK/ERR.</summary>
    public class ServerConnection
    {
        public static ServerConnection Current { get; set; }

        private readonly string _host;
        private readonly int _port;

        public ServerConnection(string host, int port)
        {
            _host = host;
            _port = port;
        }

        private static string Clean(string s)
        {
            return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>Виконує запит; повертає рядки даних або кидає ServerException.</summary>
        public List<string[]> Send(string command, params object[] args)
        {
            var sb = new StringBuilder(command);
            foreach (var a in args) sb.Append('\t').Append(Clean(Convert.ToString(a)));

            try
            {
                using (var client = new TcpClient())
                {
                    var connect = client.BeginConnect(_host, _port, null, null);
                    if (!connect.AsyncWaitHandle.WaitOne(3000))
                        throw new ServerException("Сервер " + _host + ":" + _port + " не відповідає");
                    client.EndConnect(connect);
                    client.ReceiveTimeout = 5000;

                    using (var stream = client.GetStream())
                    using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
                    {
                        writer.WriteLine(sb.ToString());
                        string header = reader.ReadLine();
                        if (header == null) throw new ServerException("Сервер закрив з'єднання");
                        var h = header.Split('\t');
                        if (h[0] == "ERR") throw new ServerException(h.Length > 1 ? h[1] : "Невідома помилка");
                        if (h[0] != "OK") throw new ServerException("Некоректна відповідь сервера");

                        int count = int.Parse(h[1]);
                        var rows = new List<string[]>(count);
                        for (int i = 0; i < count; i++) rows.Add((reader.ReadLine() ?? "").Split('\t'));
                        writer.WriteLine("QUIT");
                        return rows;
                    }
                }
            }
            catch (SocketException ex) { throw new ServerException("Помилка з'єднання з сервером: " + ex.Message); }
            catch (IOException ex) { throw new ServerException("Помилка передачі даних: " + ex.Message); }
        }
    }
}
