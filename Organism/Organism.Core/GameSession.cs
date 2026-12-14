using System;
using System.Collections.Generic;

namespace Organism.Core
{
    public enum GameState
    {
        Running,
        Paused,
        Won,     // организм достиг максимального размера
        TimeUp   // время раунда истекло
    }

    /// <summary>
    /// Игровая логика одного раунда: поле, персонаж, блуждающие клетки, очки, таймер.
    /// Класс не зависит от интерфейса и графики, поэтому его можно тестировать отдельно.
    /// </summary>
    public sealed class GameSession
    {
        /// <summary>Очков за одно увеличение = PointsPerLevel * текущий уровень.</summary>
        public const int PointsPerLevel = 10;

        private readonly Settings _settings;
        private readonly Random _rnd;

        public float Width { get; private set; }
        public float Height { get; private set; }

        public PlayerCell Player { get; private set; }
        public List<WanderingCell> Cells { get; private set; }

        public int Score { get; private set; }
        public int GrowCount { get; private set; }
        public int ResetCount { get; private set; }
        public float TimeLeft { get; private set; }
        public GameState State { get; private set; }

        /// <summary>Организм вырос (после увеличения).</summary>
        public event EventHandler Grown;
        /// <summary>Организм превращён в одноклеточное.</summary>
        public event EventHandler Reset;
        /// <summary>Изменилось состояние игры (пауза, победа, конец времени).</summary>
        public event EventHandler StateChanged;

        /// <summary>Максимальный радиус организма: достижение = победа в раунде.</summary>
        public float MaxRadius
        {
            get { return Math.Min(Width, Height) * 0.3f; }
        }

        public GameSession(Settings settings, float width, float height, Random rnd)
        {
            _settings = settings;
            _rnd = rnd ?? new Random();
            Width = width;
            Height = height;
            Cells = new List<WanderingCell>();
            Start();
        }

        public GameSession(Settings settings, float width, float height)
            : this(settings, width, height, null)
        {
        }

        /// <summary>Начать раунд заново с текущими настройками.</summary>
        public void Start()
        {
            Cells.Clear();
            Player = new PlayerCell(Width / 2f, Height / 2f);
            Score = 0;
            GrowCount = 0;
            ResetCount = 0;
            TimeLeft = _settings.RoundSeconds;

            int bad = (int)Math.Round(_settings.CellCount * _settings.BadPercent / 100.0);
            int good = _settings.CellCount - bad;
            for (int i = 0; i < good; i++) Cells.Add(Spawn(CellKind.Good));
            for (int i = 0; i < bad; i++) Cells.Add(Spawn(CellKind.Bad));

            SetState(GameState.Running);
        }

        /// <summary>Изменение размеров поля (при изменении размера окна).</summary>
        public void Resize(float width, float height)
        {
            if (width < 50 || height < 50) return;
            Width = width;
            Height = height;
            foreach (WanderingCell c in Cells)
            {
                c.X = Math.Max(c.Radius, Math.Min(Width - c.Radius, c.X));
                c.Y = Math.Max(c.Radius, Math.Min(Height - c.Radius, c.Y));
            }
            float maxR = MaxRadius;
            if (Player.Radius > maxR) Player.Radius = maxR;
            Player.X = Math.Max(Player.Radius, Math.Min(Width - Player.Radius, Player.X));
            Player.Y = Math.Max(Player.Radius, Math.Min(Height - Player.Radius, Player.Y));
        }

        public void TogglePause()
        {
            if (State == GameState.Running) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Running);
        }

        public void Pause()
        {
            if (State == GameState.Running) SetState(GameState.Paused);
        }

        /// <summary>
        /// Один шаг игры. (dirX, dirY) — направление, заданное игроком (-1, 0 или 1 по каждой оси).
        /// </summary>
        public void Update(float dt, float dirX, float dirY)
        {
            if (State != GameState.Running) return;

            TimeLeft -= dt;
            if (TimeLeft <= 0)
            {
                TimeLeft = 0;
                SetState(GameState.TimeUp);
                return;
            }

            Player.Move(dirX, dirY, (float)_settings.PlayerSpeed * dt, Width, Height, _settings.WrapAround);

            foreach (WanderingCell c in Cells)
                c.Update(dt, (float)_settings.WanderSpeed, Width, Height);

            for (int i = Cells.Count - 1; i >= 0; i--)
            {
                WanderingCell c = Cells[i];
                if (!Player.Intersects(c)) continue;

                // Съеденная клетка заменяется новой того же типа — соотношение типов постоянно.
                Cells[i] = Spawn(c.Kind);
                c.Interact(this);
                if (State != GameState.Running) break;
            }
        }

        // ---- вызываются из WanderingCell.Interact ----

        internal void OnPlayerGrow()
        {
            bool reachedMax = Player.Grow(_settings.GrowthFactor, MaxRadius);
            GrowCount++;
            Score += PointsPerLevel * Player.Level;
            if (Grown != null) Grown(this, EventArgs.Empty);

            if (reachedMax)
            {
                Score += 100 + (int)TimeLeft * 5; // бонус за победу и оставшееся время
                SetState(GameState.Won);
            }
        }

        internal void OnPlayerReset()
        {
            Player.ResetToSingle();
            ResetCount++;
            if (Reset != null) Reset(this, EventArgs.Empty);
        }

        /// <summary>Создаёт новую клетку в случайном месте, не слишком близко к персонажу.</summary>
        private WanderingCell Spawn(CellKind kind)
        {
            float r = 6f + (float)_rnd.NextDouble() * 8f;
            float x = 0, y = 0;
            float minDist = Player.Radius + r + 80f;
            for (int attempt = 0; attempt < 50; attempt++)
            {
                x = r + (float)_rnd.NextDouble() * Math.Max(1f, Width - 2 * r);
                y = r + (float)_rnd.NextDouble() * Math.Max(1f, Height - 2 * r);
                if (Player.DistanceTo(x, y) >= minDist) break;
            }
            if (kind == CellKind.Bad) return new BadCell(_rnd, x, y, r);
            return new GoodCell(_rnd, x, y, r);
        }

        private void SetState(GameState state)
        {
            State = state;
            if (StateChanged != null) StateChanged(this, EventArgs.Empty);
        }
    }
}
