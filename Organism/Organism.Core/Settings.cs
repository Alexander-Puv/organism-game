using System;

namespace Organism.Core
{
    /// <summary>
    /// Пользовательские настройки игры (10 параметров, требование задания: более 5).
    /// Все значения при присвоении приводятся к допустимому диапазону, поэтому
    /// повреждённый файл настроек не может сломать игру.
    /// </summary>
    public sealed class Settings
    {
        private string _playerName = "Игрок";
        private int _themeIndex;
        private int _cellCount = 25;
        private int _badPercent = 25;
        private double _growthFactor = 2.0;
        private double _playerSpeed = 220;
        private double _wanderSpeed = 70;
        private int _roundSeconds = 90;

        /// <summary>1. Имя игрока (попадает в таблицу рекордов).</summary>
        public string PlayerName
        {
            get { return _playerName; }
            set
            {
                string v = (value ?? "").Replace(';', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
                if (v.Length == 0) v = "Игрок";
                if (v.Length > 20) v = v.Substring(0, 20);
                _playerName = v;
            }
        }

        /// <summary>2. Индекс темы оформления (0..2).</summary>
        public int ThemeIndex
        {
            get { return _themeIndex; }
            set { _themeIndex = Clamp(value, 0, Theme.All.Length - 1); }
        }

        /// <summary>3. Количество блуждающих клеток на поле (5..80).</summary>
        public int CellCount
        {
            get { return _cellCount; }
            set { _cellCount = Clamp(value, 5, 80); }
        }

        /// <summary>4. Доля «плохих» клеток, % (0..80).</summary>
        public int BadPercent
        {
            get { return _badPercent; }
            set { _badPercent = Clamp(value, 0, 80); }
        }

        /// <summary>5. Коэффициент N: во сколько раз растёт размер (площадь) организма (1.1..4).</summary>
        public double GrowthFactor
        {
            get { return _growthFactor; }
            set { _growthFactor = Clamp(value, 1.1, 4.0); }
        }

        /// <summary>6. Скорость персонажа, пикс/с (80..600).</summary>
        public double PlayerSpeed
        {
            get { return _playerSpeed; }
            set { _playerSpeed = Clamp(value, 80, 600); }
        }

        /// <summary>7. Скорость блуждающих клеток, пикс/с (10..250).</summary>
        public double WanderSpeed
        {
            get { return _wanderSpeed; }
            set { _wanderSpeed = Clamp(value, 10, 250); }
        }

        /// <summary>8. Длительность раунда, с (20..600).</summary>
        public int RoundSeconds
        {
            get { return _roundSeconds; }
            set { _roundSeconds = Clamp(value, 20, 600); }
        }

        /// <summary>9. Показывать сетку на игровом поле.</summary>
        public bool ShowGrid { get; set; }

        /// <summary>10. Звуковые сигналы при событиях.</summary>
        public bool SoundEnabled { get; set; }

        /// <summary>11. Выход за край поля переносит персонажа на противоположную сторону.</summary>
        public bool WrapAround { get; set; }

        public Settings()
        {
            ShowGrid = true;
            SoundEnabled = true;
            WrapAround = false;
        }

        public Theme Theme
        {
            get { return Theme.ByIndex(_themeIndex); }
        }

        /// <summary>Создаёт копию (нужна окну настроек, чтобы можно было отменить изменения).</summary>
        public Settings Clone()
        {
            return (Settings)MemberwiseClone();
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static double Clamp(double v, double min, double max)
        {
            if (double.IsNaN(v)) return min;
            return v < min ? min : (v > max ? max : v);
        }
    }
}
