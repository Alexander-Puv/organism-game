using System;
using System.Diagnostics;
using System.Drawing;
using System.Media;
using System.Windows.Forms;
using Organism.Core;

namespace Organism.Game
{
    /// <summary>Главное окно: меню, игровое поле, строка состояния и игровой цикл на таймере.</summary>
    public sealed class MainForm : Form
    {
        private readonly Timer _timer = new Timer();
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly GameCanvas _canvas = new GameCanvas();
        private readonly MenuStrip _menu = new MenuStrip();
        private readonly StatusStrip _status = new StatusStrip();
        private readonly ToolStripStatusLabel _lblScore = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _lblLevel = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _lblTime = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _lblBest = new ToolStripStatusLabel();
        private readonly ToolStripMenuItem _miPause = new ToolStripMenuItem("Пауза");

        private Settings _settings;
        private ScoreBoard _board;
        private GameSession _session;
        private float _animTime;
        private bool _resultSaved;

        public MainForm()
        {
            Text = "Игра «Организм»";
            ClientSize = new Size(900, 620);
            MinimumSize = new Size(560, 460);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            BuildMenu();
            BuildStatus();

            _canvas.Dock = DockStyle.Fill;
            Controls.Add(_canvas);
            Controls.Add(_status);
            Controls.Add(_menu);
            MainMenuStrip = _menu;
            _canvas.BringToFront();

            _settings = SettingsStorage.Load(AppPaths.SettingsFile);
            _board = ScoreBoard.Load(AppPaths.ScoresFile);
            _canvas.Settings = _settings;

            _timer.Interval = 15;
            _timer.Tick += OnTick;

            Shown += delegate { StartNewGame(); };
            Deactivate += delegate { if (_session != null) _session.Pause(); };
            FormClosing += delegate { _timer.Stop(); };
        }

        // ---------- построение интерфейса ----------

        private void BuildMenu()
        {
            ToolStripMenuItem game = new ToolStripMenuItem("Игра");
            ToolStripMenuItem miNew = new ToolStripMenuItem("Новая игра", null, delegate { StartNewGame(); });
            miNew.ShortcutKeys = Keys.F2;
            _miPause.Click += delegate { TogglePause(); };
            ToolStripMenuItem miScores = new ToolStripMenuItem("Таблица рекордов…", null, delegate { ShowScores(); });
            ToolStripMenuItem miExit = new ToolStripMenuItem("Выход", null, delegate { Close(); });
            game.DropDownItems.AddRange(new ToolStripItem[] { miNew, _miPause, new ToolStripSeparator(), miScores, new ToolStripSeparator(), miExit });

            ToolStripMenuItem miSettings = new ToolStripMenuItem("Настройки…", null, delegate { ShowSettings(); });
            miSettings.ShortcutKeys = Keys.F3;

            ToolStripMenuItem help = new ToolStripMenuItem("Справка");
            help.DropDownItems.Add(new ToolStripMenuItem("Правила игры", null, delegate { ShowRules(); }));
            help.DropDownItems.Add(new ToolStripMenuItem("О программе", null, delegate { ShowAbout(); }));

            _menu.Items.AddRange(new ToolStripItem[] { game, miSettings, help });
            _menu.MenuDeactivate += delegate { _canvas.Focus(); };
        }

        private void BuildStatus()
        {
            _lblScore.AutoSize = false; _lblScore.Width = 130; _lblScore.TextAlign = ContentAlignment.MiddleLeft;
            _lblLevel.AutoSize = false; _lblLevel.Width = 150; _lblLevel.TextAlign = ContentAlignment.MiddleLeft;
            _lblTime.AutoSize = false; _lblTime.Width = 110; _lblTime.TextAlign = ContentAlignment.MiddleLeft;
            _lblBest.Spring = true; _lblBest.TextAlign = ContentAlignment.MiddleRight;
            _status.Items.AddRange(new ToolStripItem[] { _lblScore, _lblLevel, _lblTime, _lblBest });
        }

        // ---------- игровой цикл ----------

        private void StartNewGame()
        {
            if (_session != null)
            {
                _session.Grown -= OnGrown;
                _session.Reset -= OnReset;
                _session.StateChanged -= OnStateChanged;
            }

            _session = new GameSession(_settings, _canvas.ClientSize.Width, _canvas.ClientSize.Height);
            _session.Grown += OnGrown;
            _session.Reset += OnReset;
            _session.StateChanged += OnStateChanged;

            _canvas.Session = _session;
            _canvas.Settings = _settings;
            _resultSaved = false;
            _animTime = 0;
            _clock.Restart();
            _timer.Start();
            UpdateStatus();
            _canvas.Focus();
        }

        private void OnTick(object sender, EventArgs e)
        {
            float dt = (float)_clock.Elapsed.TotalSeconds;
            _clock.Restart();
            if (dt > 0.05f) dt = 0.05f; // защита от «скачка» после подвисания окна

            _animTime += dt;
            _canvas.AnimationTime = _animTime;
            _session.Update(dt, _canvas.DirX, _canvas.DirY);
            UpdateStatus();
            _canvas.Invalidate();
        }

        private void TogglePause()
        {
            if (_session == null) return;
            _session.TogglePause();
            _canvas.Focus();
        }

        private void UpdateStatus()
        {
            _lblScore.Text = "Очки: " + _session.Score;
            _lblLevel.Text = "Размер: ×" + Math.Pow(_settings.GrowthFactor, _session.Player.Level).ToString("0.#") +
                             " (ур. " + _session.Player.Level + ")";
            int t = (int)Math.Ceiling(_session.TimeLeft);
            _lblTime.Text = "Время: " + (t / 60) + ":" + (t % 60).ToString("00");
            int best = Math.Max(_board.Best, _session.Score);
            _lblBest.Text = "Рекорд: " + best + "   |   " + _settings.PlayerName;
            _miPause.Text = _session.State == GameState.Paused ? "Продолжить" : "Пауза";
        }

        // ---------- события игры ----------

        private void OnGrown(object sender, EventArgs e)
        {
            Beep(SystemSounds.Asterisk);
        }

        private void OnReset(object sender, EventArgs e)
        {
            Beep(SystemSounds.Hand);
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            if (_session.State == GameState.Won || _session.State == GameState.TimeUp)
            {
                Beep(SystemSounds.Exclamation);
                if (!_resultSaved && _session.Score > 0)
                {
                    _board.Add(_settings.PlayerName, _session.Score, DateTime.Now);
                    try { _board.Save(AppPaths.ScoresFile); }
                    catch (Exception) { /* нет доступа к файлу — игра продолжает работать */ }
                }
                _resultSaved = true;
            }
        }

        private void Beep(SystemSound sound)
        {
            if (_settings.SoundEnabled) sound.Play();
        }

        // ---------- клавиши и диалоги ----------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.P)
            {
                TogglePause();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private void ShowSettings()
        {
            if (_session != null) _session.Pause();
            using (SettingsForm dlg = new SettingsForm(_settings))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings = dlg.Result;
                    try { SettingsStorage.Save(_settings, AppPaths.SettingsFile); }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Не удалось сохранить настройки: " + ex.Message, Text,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    StartNewGame(); // новые параметры применяются с новой игры
                }
            }
            _canvas.Focus();
        }

        private void ShowScores()
        {
            if (_session != null) _session.Pause();
            using (ScoresForm dlg = new ScoresForm(_board, AppPaths.ScoresFile))
                dlg.ShowDialog(this);
            UpdateStatus();
            _canvas.Focus();
        }

        private void ShowRules()
        {
            if (_session != null) _session.Pause();
            MessageBox.Show(this,
                "Вы управляете организмом — одной клеткой.\n\n" +
                "• Управление: стрелки или W A S D.\n" +
                "• Коснитесь обычной («хорошей») клетки — организм вырастет в N раз (N задаётся в настройках).\n" +
                "• Коснитесь «плохой» клетки (красная, с шипами) — организм снова станет одноклеточным.\n" +
                "• Очки начисляются за каждое увеличение: 10 × номер уровня.\n" +
                "• Раунд заканчивается победой (организм достиг максимального размера) или по истечении времени.\n\n" +
                "Пробел / P — пауза, F2 — новая игра, F3 — настройки.",
                "Правила игры", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _canvas.Focus();
        }

        private void ShowAbout()
        {
            if (_session != null) _session.Pause();
            MessageBox.Show(this,
                "Игра «Организм»\nКурсовая работа по дисциплине «Объектно-ориентированное программирование»\n" +
                "СКФУ, направление 09.03.02 «Информационные системы и технологии»\n\n" +
                "C#, .NET Framework, Windows Forms, GDI+",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _canvas.Focus();
        }
    }
}
