using System;
using System.Drawing;
using System.Windows.Forms;
using Organism.Core;

namespace Organism.Game
{
    /// <summary>Окно с таблицей рекордов (10 лучших результатов).</summary>
    public sealed class ScoresForm : Form
    {
        private readonly ListView _list = new ListView();
        private readonly ScoreBoard _board;
        private readonly string _path;

        public ScoresForm(ScoreBoard board, string path)
        {
            _board = board;
            _path = path;

            Text = "Таблица рекордов";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 380);

            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.GridLines = true;
            _list.Location = new Point(12, 12);
            _list.Size = new Size(416, 312);
            _list.Columns.Add("№", 40);
            _list.Columns.Add("Игрок", 160);
            _list.Columns.Add("Очки", 70);
            _list.Columns.Add("Дата", 130);

            Button clear = new Button { Text = "Очистить", Location = new Point(12, 338), Size = new Size(100, 28) };
            Button close = new Button { Text = "Закрыть", DialogResult = DialogResult.Cancel, Location = new Point(328, 338), Size = new Size(100, 28) };
            clear.Click += OnClear;
            Controls.AddRange(new Control[] { _list, clear, close });
            CancelButton = close;

            Fill();
        }

        private void Fill()
        {
            _list.Items.Clear();
            for (int i = 0; i < _board.Entries.Count; i++)
            {
                ScoreEntry e = _board.Entries[i];
                ListViewItem item = new ListViewItem((i + 1).ToString());
                item.SubItems.Add(e.Name);
                item.SubItems.Add(e.Score.ToString());
                item.SubItems.Add(e.Date.ToString("dd.MM.yyyy HH:mm"));
                _list.Items.Add(item);
            }
        }

        private void OnClear(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, "Удалить все рекорды?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            _board.Clear();
            try { _board.Save(_path); }
            catch (Exception) { }
            Fill();
        }
    }
}
