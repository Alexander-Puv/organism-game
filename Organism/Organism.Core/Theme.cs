using System.Drawing;

namespace Organism.Core
{
    /// <summary>
    /// Тема оформления: набор цветов для поля и всех типов клеток.
    /// Тем ровно три (требование задания); выбор темы хранится в пользовательских настройках.
    /// </summary>
    public sealed class Theme
    {
        public string Name { get; private set; }
        public Color Background { get; private set; }
        public Color Grid { get; private set; }
        public Color PlayerEdge { get; private set; }
        public Color PlayerCenter { get; private set; }
        public Color PlayerNucleus { get; private set; }
        public Color GoodEdge { get; private set; }
        public Color GoodCenter { get; private set; }
        public Color GoodNucleus { get; private set; }
        public Color BadEdge { get; private set; }
        public Color BadCenter { get; private set; }
        public Color BadNucleus { get; private set; }
        public Color Text { get; private set; }

        private Theme() { }

        private static Color C(int r, int g, int b)
        {
            return Color.FromArgb(r, g, b);
        }

        /// <summary>Все доступные темы оформления.</summary>
        public static readonly Theme[] All = new Theme[]
        {
            new Theme
            {
                Name = "Микроскоп (тёмная)",
                Background = C(14, 22, 38), Grid = C(26, 40, 64), Text = C(225, 235, 245),
                PlayerEdge = C(40, 170, 100), PlayerCenter = C(190, 255, 210), PlayerNucleus = C(20, 90, 60),
                GoodEdge = C(60, 140, 230), GoodCenter = C(190, 225, 255), GoodNucleus = C(25, 70, 140),
                BadEdge = C(215, 50, 60), BadCenter = C(255, 170, 160), BadNucleus = C(90, 10, 20)
            },
            new Theme
            {
                Name = "Лаборатория (светлая)",
                Background = C(242, 246, 250), Grid = C(216, 224, 234), Text = C(30, 40, 55),
                PlayerEdge = C(30, 110, 215), PlayerCenter = C(185, 215, 255), PlayerNucleus = C(15, 55, 130),
                GoodEdge = C(60, 170, 90), GoodCenter = C(200, 245, 205), GoodNucleus = C(25, 100, 50),
                BadEdge = C(205, 55, 55), BadCenter = C(255, 190, 185), BadNucleus = C(100, 15, 15)
            },
            new Theme
            {
                Name = "Болото (зелёная)",
                Background = C(24, 38, 22), Grid = C(36, 56, 33), Text = C(230, 240, 210),
                PlayerEdge = C(235, 190, 50), PlayerCenter = C(255, 240, 170), PlayerNucleus = C(130, 85, 10),
                GoodEdge = C(110, 195, 80), GoodCenter = C(205, 245, 175), GoodNucleus = C(40, 100, 30),
                BadEdge = C(165, 60, 150), BadCenter = C(235, 170, 225), BadNucleus = C(70, 15, 65)
            }
        };

        /// <summary>Возвращает тему по индексу (с защитой от выхода за границы).</summary>
        public static Theme ByIndex(int index)
        {
            if (index < 0) index = 0;
            if (index >= All.Length) index = All.Length - 1;
            return All[index];
        }
    }
}
