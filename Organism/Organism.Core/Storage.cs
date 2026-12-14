using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Organism.Core
{
    /// <summary>Пути к файлам приложения (папка в профиле пользователя).</summary>
    public static class AppPaths
    {
        public static string Folder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "OrganismGame");
            }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(Folder, "settings.ini"); }
        }

        public static string ScoresFile
        {
            get { return Path.Combine(Folder, "scores.txt"); }
        }
    }

    /// <summary>Чтение и запись настроек в текстовый файл формата «ключ=значение» (System.IO).</summary>
    public static class SettingsStorage
    {
        public static Settings Load(string path)
        {
            Settings s = new Settings();
            if (!File.Exists(path)) return s;

            try
            {
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    Apply(s, line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return s;
        }

        public static void Save(Settings s, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            CultureInfo inv = CultureInfo.InvariantCulture;
            using (StreamWriter w = new StreamWriter(path, false, Encoding.UTF8))
            {
                w.WriteLine("# Настройки игры «Организм»");
                w.WriteLine("PlayerName=" + s.PlayerName);
                w.WriteLine("Theme=" + s.ThemeIndex.ToString(inv));
                w.WriteLine("CellCount=" + s.CellCount.ToString(inv));
                w.WriteLine("BadPercent=" + s.BadPercent.ToString(inv));
                w.WriteLine("GrowthFactor=" + s.GrowthFactor.ToString("0.##", inv));
                w.WriteLine("PlayerSpeed=" + s.PlayerSpeed.ToString("0.##", inv));
                w.WriteLine("WanderSpeed=" + s.WanderSpeed.ToString("0.##", inv));
                w.WriteLine("RoundSeconds=" + s.RoundSeconds.ToString(inv));
                w.WriteLine("ShowGrid=" + s.ShowGrid.ToString(inv));
                w.WriteLine("Sound=" + s.SoundEnabled.ToString(inv));
                w.WriteLine("WrapAround=" + s.WrapAround.ToString(inv));
            }
        }

        private static void Apply(Settings s, string key, string value)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            int i;
            double d;
            bool b;

            switch (key)
            {
                case "PlayerName": s.PlayerName = value; break;
                case "Theme": if (int.TryParse(value, NumberStyles.Integer, inv, out i)) s.ThemeIndex = i; break;
                case "CellCount": if (int.TryParse(value, NumberStyles.Integer, inv, out i)) s.CellCount = i; break;
                case "BadPercent": if (int.TryParse(value, NumberStyles.Integer, inv, out i)) s.BadPercent = i; break;
                case "GrowthFactor": if (double.TryParse(value, NumberStyles.Float, inv, out d)) s.GrowthFactor = d; break;
                case "PlayerSpeed": if (double.TryParse(value, NumberStyles.Float, inv, out d)) s.PlayerSpeed = d; break;
                case "WanderSpeed": if (double.TryParse(value, NumberStyles.Float, inv, out d)) s.WanderSpeed = d; break;
                case "RoundSeconds": if (int.TryParse(value, NumberStyles.Integer, inv, out i)) s.RoundSeconds = i; break;
                case "ShowGrid": if (bool.TryParse(value, out b)) s.ShowGrid = b; break;
                case "Sound": if (bool.TryParse(value, out b)) s.SoundEnabled = b; break;
                case "WrapAround": if (bool.TryParse(value, out b)) s.WrapAround = b; break;
            }
        }
    }

    /// <summary>Запись таблицы рекордов.</summary>
    public sealed class ScoreEntry
    {
        public string Name { get; set; }
        public int Score { get; set; }
        public DateTime Date { get; set; }
    }

    /// <summary>Таблица рекордов (10 лучших результатов), хранится в текстовом файле.</summary>
    public sealed class ScoreBoard
    {
        public const int MaxEntries = 10;

        public List<ScoreEntry> Entries { get; private set; }

        public ScoreBoard()
        {
            Entries = new List<ScoreEntry>();
        }

        public int Best
        {
            get { return Entries.Count > 0 ? Entries[0].Score : 0; }
        }

        /// <summary>Добавляет результат; возвращает место в таблице (с 1) или 0, если не попал в десятку.</summary>
        public int Add(string name, int score, DateTime date)
        {
            ScoreEntry e = new ScoreEntry { Name = name, Score = score, Date = date };
            int pos = 0;
            while (pos < Entries.Count && Entries[pos].Score >= score) pos++;
            Entries.Insert(pos, e);
            if (Entries.Count > MaxEntries) Entries.RemoveRange(MaxEntries, Entries.Count - MaxEntries);
            return pos < MaxEntries ? pos + 1 : 0;
        }

        public void Clear()
        {
            Entries.Clear();
        }

        public static ScoreBoard Load(string path)
        {
            ScoreBoard board = new ScoreBoard();
            if (!File.Exists(path)) return board;

            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string[] p = line.Split(';');
                    if (p.Length != 3) continue;
                    int score;
                    DateTime date;
                    if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out score)) continue;
                    if (!DateTime.TryParse(p[2], CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) continue;
                    board.Entries.Add(new ScoreEntry { Name = p[0], Score = score, Date = date });
                }
                board.Entries.Sort(delegate (ScoreEntry a, ScoreEntry b) { return b.Score.CompareTo(a.Score); });
                if (board.Entries.Count > MaxEntries)
                    board.Entries.RemoveRange(MaxEntries, board.Entries.Count - MaxEntries);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return board;
        }

        public void Save(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            using (StreamWriter w = new StreamWriter(path, false, Encoding.UTF8))
            {
                foreach (ScoreEntry e in Entries)
                    w.WriteLine(e.Name + ";" + e.Score.ToString(CultureInfo.InvariantCulture) + ";" +
                                e.Date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            }
        }
    }
}
