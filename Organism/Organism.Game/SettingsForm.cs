using System;
using System.Drawing;
using System.Windows.Forms;
using Organism.Core;

namespace Organism.Game
{
    /// <summary>Окно пользовательских настроек. Работает с копией настроек: «Отмена» ничего не меняет.</summary>
    public sealed class SettingsForm : Form
    {
        private readonly TextBox _txtName = new TextBox();
        private readonly ComboBox _cmbTheme = new ComboBox();
        private readonly NumericUpDown _nudCells = new NumericUpDown();
        private readonly NumericUpDown _nudBad = new NumericUpDown();
        private readonly NumericUpDown _nudGrowth = new NumericUpDown();
        private readonly NumericUpDown _nudPlayerSpeed = new NumericUpDown();
        private readonly NumericUpDown _nudWanderSpeed = new NumericUpDown();
        private readonly NumericUpDown _nudRound = new NumericUpDown();
        private readonly CheckBox _chkGrid = new CheckBox();
        private readonly CheckBox _chkSound = new CheckBox();
        private readonly CheckBox _chkWrap = new CheckBox();

        /// <summary>Результат после нажатия «ОК».</summary>
        public Settings Result { get; private set; }

        public SettingsForm(Settings current)
        {
            Result = current.Clone();

            Text = "Настройки";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 440);

            int y = 16;
            AddRow("Имя игрока:", _txtName, ref y);
            _txtName.MaxLength = 20;

            _cmbTheme.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (Theme t in Theme.All) _cmbTheme.Items.Add(t.Name);
            AddRow("Тема оформления:", _cmbTheme, ref y);

            Setup(_nudCells, 5, 80, 0, 1);
            AddRow("Количество клеток:", _nudCells, ref y);
            Setup(_nudBad, 0, 80, 0, 5);
            AddRow("Доля «плохих» клеток, %:", _nudBad, ref y);
            Setup(_nudGrowth, 1.1m, 4.0m, 1, 0.1m);
            AddRow("Рост организма N (раз):", _nudGrowth, ref y);
            Setup(_nudPlayerSpeed, 80, 600, 0, 10);
            AddRow("Скорость персонажа:", _nudPlayerSpeed, ref y);
            Setup(_nudWanderSpeed, 10, 250, 0, 5);
            AddRow("Скорость клеток:", _nudWanderSpeed, ref y);
            Setup(_nudRound, 20, 600, 0, 10);
            AddRow("Длительность раунда, с:", _nudRound, ref y);

            AddCheck("Показывать сетку", _chkGrid, ref y);
            AddCheck("Звуковые сигналы", _chkSound, ref y);
            AddCheck("Переход через края поля", _chkWrap, ref y);

            Button ok = new Button { Text = "ОК", DialogResult = DialogResult.OK, Location = new Point(150, ClientSize.Height - 46), Size = new Size(80, 28) };
            Button cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Location = new Point(240, ClientSize.Height - 46), Size = new Size(80, 28) };
            Button defaults = new Button { Text = "По умолчанию", Location = new Point(16, ClientSize.Height - 46), Size = new Size(110, 28) };
            ok.Click += OnOk;
            defaults.Click += delegate { LoadValues(new Settings()); };
            Controls.AddRange(new Control[] { ok, cancel, defaults });
            AcceptButton = ok;
            CancelButton = cancel;

            LoadValues(current);
        }

        private void AddRow(string caption, Control box, ref int y)
        {
            Controls.Add(new Label { Text = caption, Location = new Point(16, y + 4), Size = new Size(190, 20) });
            box.Location = new Point(215, y);
            box.Size = new Size(185, 24);
            Controls.Add(box);
            y += 36;
        }

        private void AddCheck(string caption, CheckBox box, ref int y)
        {
            box.Text = caption;
            box.Location = new Point(16, y);
            box.Size = new Size(300, 22);
            Controls.Add(box);
            y += 28;
        }

        private static void Setup(NumericUpDown n, decimal min, decimal max, int decimals, decimal step)
        {
            n.Minimum = min;
            n.Maximum = max;
            n.DecimalPlaces = decimals;
            n.Increment = step;
        }

        private static decimal Fit(NumericUpDown n, double v)
        {
            decimal d = (decimal)v;
            return d < n.Minimum ? n.Minimum : (d > n.Maximum ? n.Maximum : d);
        }

        private void LoadValues(Settings s)
        {
            _txtName.Text = s.PlayerName;
            _cmbTheme.SelectedIndex = s.ThemeIndex;
            _nudCells.Value = Fit(_nudCells, s.CellCount);
            _nudBad.Value = Fit(_nudBad, s.BadPercent);
            _nudGrowth.Value = Fit(_nudGrowth, s.GrowthFactor);
            _nudPlayerSpeed.Value = Fit(_nudPlayerSpeed, s.PlayerSpeed);
            _nudWanderSpeed.Value = Fit(_nudWanderSpeed, s.WanderSpeed);
            _nudRound.Value = Fit(_nudRound, s.RoundSeconds);
            _chkGrid.Checked = s.ShowGrid;
            _chkSound.Checked = s.SoundEnabled;
            _chkWrap.Checked = s.WrapAround;
        }

        private void OnOk(object sender, EventArgs e)
        {
            Settings s = new Settings();
            s.PlayerName = _txtName.Text;
            s.ThemeIndex = _cmbTheme.SelectedIndex;
            s.CellCount = (int)_nudCells.Value;
            s.BadPercent = (int)_nudBad.Value;
            s.GrowthFactor = (double)_nudGrowth.Value;
            s.PlayerSpeed = (double)_nudPlayerSpeed.Value;
            s.WanderSpeed = (double)_nudWanderSpeed.Value;
            s.RoundSeconds = (int)_nudRound.Value;
            s.ShowGrid = _chkGrid.Checked;
            s.SoundEnabled = _chkSound.Checked;
            s.WrapAround = _chkWrap.Checked;
            Result = s;
        }
    }
}
