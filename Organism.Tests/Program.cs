using System;
using System.IO;
using Organism.Core;

namespace Organism.Tests
{
    /// <summary>Консольные проверки игровой логики (без графики).</summary>
    internal static class Program
    {
        private static int _fail;

        private static void Check(bool ok, string name)
        {
            Console.WriteLine((ok ? "OK   " : "FAIL ") + name);
            if (!ok) _fail++;
        }

        private static int Main()
        {
            Random rnd = new Random(1);

            // 1. Рост: площадь увеличивается ровно в N раз
            PlayerCell p = new PlayerCell(100, 100);
            float a0 = p.Radius * p.Radius;
            p.Grow(2.0, 1000);
            Check(Math.Abs(p.Radius * p.Radius / a0 - 2.0) < 1e-3, "рост: площадь x2");
            Check(p.Level == 1, "рост: уровень 1");

            // 2. Сброс в одноклеточное
            p.ResetToSingle();
            Check(p.Radius == PlayerCell.StartRadius && p.Level == 0, "сброс в одноклеточное");

            // 3. Столкновение с хорошей клеткой
            Settings s = new Settings { CellCount = 20, BadPercent = 25 };
            GameSession g = new GameSession(s, 800, 600, new Random(2));
            int bad0 = 0;
            foreach (WanderingCell c in g.Cells) if (c.Kind == CellKind.Bad) bad0++;
            Check(g.Cells.Count == 20 && bad0 == 5, "состав поля: 20 клеток, из них 5 плохих");

            int grown = 0, reset = 0;
            g.Grown += delegate { grown++; };
            g.Reset += delegate { reset++; };
            g.Cells.Clear();
            g.Cells.Add(new GoodCell(rnd, g.Player.X, g.Player.Y, 8));
            g.Update(0.001f, 0, 0);
            Check(grown == 1 && g.Score == GameSession.PointsPerLevel && g.Player.Level == 1, "хорошая клетка: рост и очки");
            Check(g.Cells.Count == 1 && g.Cells[0].Kind == CellKind.Good, "съеденная клетка заменена новой того же типа");

            // 4. Столкновение с плохой клеткой
            g.Cells.Clear();
            g.Cells.Add(new BadCell(rnd, g.Player.X, g.Player.Y, 8));
            g.Update(0.001f, 0, 0);
            Check(reset == 1 && g.Player.Level == 0 && g.Player.Radius == PlayerCell.StartRadius, "плохая клетка: одноклеточное");
            Check(g.Score == GameSession.PointsPerLevel, "плохая клетка: очки не отнимаются");

            // 5. Победа при достижении максимального размера
            GameSession w = new GameSession(new Settings { GrowthFactor = 4.0 }, 800, 600, new Random(3));
            int guard = 0;
            while (w.State == GameState.Running && guard++ < 20)
            {
                w.Cells.Clear();
                w.Cells.Add(new GoodCell(rnd, w.Player.X, w.Player.Y, 8));
                w.Update(0.001f, 0, 0);
            }
            Check(w.State == GameState.Won && w.Player.Radius <= w.MaxRadius + 1e-3, "победа при максимальном размере");

            // 6. Конец времени
            GameSession t = new GameSession(new Settings { RoundSeconds = 20 }, 800, 600, new Random(4));
            for (int i = 0; i < 1500 && t.State == GameState.Running; i++) t.Update(0.05f, 0, 0);
            Check(t.State == GameState.TimeUp, "конец времени");

            // 7. Пауза
            GameSession q = new GameSession(new Settings(), 800, 600, new Random(5));
            q.TogglePause();
            float tl = q.TimeLeft;
            q.Update(1f, 1, 0);
            Check(q.State == GameState.Paused && q.TimeLeft == tl, "пауза останавливает игру");

            // 8. Клетки остаются в пределах поля
            GameSession m = new GameSession(new Settings { CellCount = 60, RoundSeconds = 600 }, 500, 400, new Random(6));
            bool inside = true;
            for (int i = 0; i < 20000; i++)
            {
                m.Update(0.016f, 0, 0);
                foreach (WanderingCell c in m.Cells)
                    if (c.X < 0 || c.Y < 0 || c.X > 500 || c.Y > 400) inside = false;
            }
            Check(inside, "блуждающие клетки не покидают поле");

            // 9. Движение персонажа и границы / переход через край
            PlayerCell mp = new PlayerCell(20, 20);
            mp.Move(-1, 0, 100, 400, 300, false);
            Check(mp.X == mp.Radius, "персонаж упирается в границу");
            mp.Move(-1, 0, 100, 400, 300, true);
            Check(mp.X > 300, "персонаж переходит через край");

            // 10. Настройки: ограничение диапазонов
            Settings c1 = new Settings { CellCount = 9999, BadPercent = -5, GrowthFactor = 0, ThemeIndex = 7, PlayerName = "  A;B\n " };
            Check(c1.CellCount == 80 && c1.BadPercent == 0 && c1.GrowthFactor == 1.1 && c1.ThemeIndex == 2 && c1.PlayerName == "A B", "настройки: приведение к диапазону");

            // 11. Настройки: запись и чтение файла
            string tmp = Path.Combine(Path.GetTempPath(), "org_test_" + Guid.NewGuid().ToString("N") + ".ini");
            Settings src = new Settings { PlayerName = "Тест", ThemeIndex = 2, CellCount = 33, BadPercent = 40, GrowthFactor = 1.5, PlayerSpeed = 300, WanderSpeed = 55, RoundSeconds = 120, ShowGrid = false, SoundEnabled = false, WrapAround = true };
            SettingsStorage.Save(src, tmp);
            Settings dst = SettingsStorage.Load(tmp);
            Check(dst.PlayerName == "Тест" && dst.ThemeIndex == 2 && dst.CellCount == 33 && dst.BadPercent == 40 &&
                  dst.GrowthFactor == 1.5 && dst.PlayerSpeed == 300 && dst.WanderSpeed == 55 && dst.RoundSeconds == 120 &&
                  !dst.ShowGrid && !dst.SoundEnabled && dst.WrapAround, "настройки: запись и чтение файла");
            File.WriteAllText(tmp, "мусор\nCellCount=abc\nTheme=1\n");
            Settings bad = SettingsStorage.Load(tmp);
            Check(bad.ThemeIndex == 1 && bad.CellCount == 25, "настройки: повреждённый файл не ломает загрузку");
            File.Delete(tmp);
            Check(SettingsStorage.Load(tmp).CellCount == 25, "настройки: нет файла — значения по умолчанию");

            // 12. Таблица рекордов
            ScoreBoard b = new ScoreBoard();
            for (int i = 1; i <= 12; i++) b.Add("P" + i, i * 10, DateTime.Now);
            Check(b.Entries.Count == 10 && b.Best == 120 && b.Entries[9].Score == 30, "рекорды: топ-10 по убыванию");
            string sp = Path.Combine(Path.GetTempPath(), "org_sc_" + Guid.NewGuid().ToString("N") + ".txt");
            b.Save(sp);
            ScoreBoard b2 = ScoreBoard.Load(sp);
            Check(b2.Entries.Count == 10 && b2.Best == 120, "рекорды: запись и чтение файла");
            File.Delete(sp);

            Console.WriteLine(_fail == 0 ? "\nВсе проверки пройдены." : "\nОшибок: " + _fail);
            return _fail;
        }
    }
}
