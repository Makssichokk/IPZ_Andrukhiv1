using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace LibraryServer
{
    /// <summary>Багатопотоковий TCP-сервер: окремий потік на кожного клієнта.</summary>
    public class TcpServer
    {
        private readonly int _port;
        private readonly RequestProcessor _processor;
        private TcpListener _listener;
        private volatile bool _running;
        private int _clients;

        public TcpServer(int port, RequestProcessor processor)
        {
            _port = port;
            _processor = processor;
        }

        public void Start()
        {
            _listener = new TcpListener(IPAddress.Any, _port);
            _listener.Start();
            _running = true;
            Log("Сервер запущено на порту " + _port + ". Очікування клієнтів...");
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    var t = new Thread(() => HandleClient(client)) { IsBackground = true };
                    t.Start();
                }
                catch (SocketException) { if (_running) throw; }
                catch (ObjectDisposedException) { break; }
            }
        }

        public void Stop()
        {
            _running = false;
            _listener?.Stop();
        }

        private void HandleClient(TcpClient client)
        {
            string ip = ((IPEndPoint)client.Client.RemoteEndPoint).ToString();
            Log("Підключено клієнта " + ip + " (активних: " + Interlocked.Increment(ref _clients) + ")");
            try
            {
                using (client)
                using (var stream = client.GetStream())
                using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().ToUpperInvariant() == "QUIT") break;
                        string shown = line.StartsWith("LOGIN") || line.StartsWith("REGISTER")
                            ? line.Split('\t')[0] + "\t***" : line.Replace('\t', '|');
                        Log(ip + " -> " + shown);
                        string resp = _processor.Process(line, ip);
                        writer.Write(resp);
                        Log(ip + " <- " + resp.Split('\n')[0].Replace('\t', ' '));
                    }
                }
            }
            catch (IOException) { /* клієнт розірвав з'єднання */ }
            catch (Exception ex) { Log("Помилка клієнта " + ip + ": " + ex.Message); }
            Log("Клієнт " + ip + " відключився (активних: " + Interlocked.Decrement(ref _clients) + ")");
        }

        private static readonly object ConsoleLock = new object();
        public static void Log(string msg)
        {
            lock (ConsoleLock) Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg);
        }
    }
}
