using System;
using System.Collections.Generic;
using System.Text;

namespace LibraryServer
{
    /// <summary>
    /// Текстовий протокол обміну поверх TCP.
    /// Запит:   COMMAND\targ1\targ2...\n
    /// Відповідь: OK\t&lt;кількість рядків&gt;\n + рядки даних (поля через \t)
    ///            або ERR\t&lt;повідомлення&gt;\n
    /// </summary>
    public static class Protocol
    {
        public const char Sep = '\t';
        public const int DefaultPort = 8888;

        public static string Clean(string s)
        {
            if (s == null) return "";
            return s.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        public static string Ok(IList<string[]> rows)
        {
            var sb = new StringBuilder();
            sb.Append("OK").Append(Sep).Append(rows.Count).Append('\n');
            foreach (var r in rows)
            {
                for (int i = 0; i < r.Length; i++)
                {
                    if (i > 0) sb.Append(Sep);
                    sb.Append(Clean(r[i]));
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        public static string Ok(params string[] singleRow)
        {
            var rows = new List<string[]>();
            if (singleRow != null && singleRow.Length > 0) rows.Add(singleRow);
            return Ok(rows);
        }

        public static string Err(string message)
        {
            return "ERR" + Sep + Clean(message) + "\n";
        }
    }
}
