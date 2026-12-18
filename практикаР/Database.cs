using System.IO;
using Microsoft.Data.Sqlite;

namespace практикаР
{
    /// <summary>
    /// Запись о друге в базе данных.
    /// </summary>
    public class FriendRecord
    {
        public string Id { get; set; } = "";          // уникальный ID
        public string FullName { get; set; } = "";    // ФИО
        public List<string> Crimes { get; set; } = new(); // список военных преступлений
        public string PhotoPath { get; set; } = "";   // ссылка на фотографию
        public int Points { get; set; }                // очки за преступления
        public DateTime CreatedAt { get; set; }        // время регистрации
    }

    /// <summary>
    /// Хранилище данных (SQLite): ID, ФИО, список преступлений, ссылка на фото.
    /// </summary>
    public static class Database
    {
        private static string DbPath =>
            Path.Combine(AppContext.BaseDirectory, "friends.db");

        private static string ConnString => $"Data Source={DbPath}";

        static Database()
        {
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Friends(
    Id         TEXT PRIMARY KEY,
    FullName   TEXT NOT NULL,
    Crimes     TEXT NOT NULL,
    PhotoPath  TEXT NOT NULL DEFAULT '',
    Points     INTEGER NOT NULL DEFAULT 0,
    CreatedAt  TEXT NOT NULL
);";
            cmd.ExecuteNonQuery();
        }

        /// <summary>Добавить друга.</summary>
        public static void AddFriend(FriendRecord f)
        {
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT OR REPLACE INTO Friends(Id, FullName, Crimes, PhotoPath, Points, CreatedAt)
VALUES($id,$n,$c,$p,$pts,$d)";
            cmd.Parameters.AddWithValue("$id", f.Id);
            cmd.Parameters.AddWithValue("$n", f.FullName);
            cmd.Parameters.AddWithValue("$c", string.Join("|", f.Crimes));
            cmd.Parameters.AddWithValue("$p", f.PhotoPath);
            cmd.Parameters.AddWithValue("$pts", f.Points);
            cmd.Parameters.AddWithValue("$d", f.CreatedAt.ToString("o"));
            cmd.ExecuteNonQuery();
        }

        /// <summary>Все друзья, отсортированные по очкам (по убыванию).</summary>
        public static List<FriendRecord> GetAllFriendsSortedByPoints()
        {
            var list = new List<FriendRecord>();
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, FullName, Crimes, PhotoPath, Points FROM Friends ORDER BY Points DESC, CreatedAt ASC";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new FriendRecord
                {
                    Id = r.GetString(0),
                    FullName = r.GetString(1),
                    Crimes = r.GetString(2).Split('|', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    PhotoPath = r.GetString(3),
                    Points = r.GetInt32(4),
                });
            }
            return list;
        }

        /// <summary>Место друга (1 = первый) среди всех по очкам.</summary>
        public static int GetRank(string id, int points)
        {
            var all = GetAllFriendsSortedByPoints();
            int rank = all.FindIndex(f => f.Id == id) + 1;
            return rank <= 0 ? all.Count : rank;
        }
    }
}
