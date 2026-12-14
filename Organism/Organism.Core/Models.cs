using System;

namespace Organism.Core
{
    /// <summary>Тип клетки на поле.</summary>
    public enum CellKind
    {
        Player,
        Good,
        Bad
    }

    /// <summary>
    /// Базовый класс любой клетки: положение центра и радиус.
    /// Столкновение двух клеток — пересечение окружностей.
    /// </summary>
    public abstract class Cell
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Radius { get; set; }

        public abstract CellKind Kind { get; }

        public bool Intersects(Cell other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            float rr = Radius + other.Radius;
            return dx * dx + dy * dy <= rr * rr;
        }

        public float DistanceTo(float x, float y)
        {
            float dx = X - x;
            float dy = Y - y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>
    /// Персонаж-организм. Сначала он одноклеточный (начальный радиус),
    /// каждая съеденная «хорошая» клетка увеличивает его размер в N раз.
    /// </summary>
    public sealed class PlayerCell : Cell
    {
        public const float StartRadius = 12f;

        /// <summary>Сколько раз организм вырос с момента последнего превращения в одноклеточное.</summary>
        public int Level { get; private set; }

        public override CellKind Kind
        {
            get { return CellKind.Player; }
        }

        public PlayerCell(float x, float y)
        {
            X = x;
            Y = y;
            Radius = StartRadius;
        }

        /// <summary>
        /// Перемещение по направлению (dirX, dirY) на расстояние step.
        /// При wrap = true выход за край переносит на противоположную сторону,
        /// иначе персонаж упирается в границу.
        /// </summary>
        public void Move(float dirX, float dirY, float step, float width, float height, bool wrap)
        {
            float len = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (len < 1e-6f) return;
            X += dirX / len * step;
            Y += dirY / len * step;

            if (wrap)
            {
                if (X < 0) X += width;
                if (X > width) X -= width;
                if (Y < 0) Y += height;
                if (Y > height) Y -= height;
            }
            else
            {
                if (X < Radius) X = Radius;
                if (X > width - Radius) X = width - Radius;
                if (Y < Radius) Y = Radius;
                if (Y > height - Radius) Y = height - Radius;
            }
        }

        /// <summary>
        /// Увеличивает размер (площадь) в areaFactor раз, то есть радиус — в sqrt(areaFactor).
        /// Радиус ограничен maxRadius. Возвращает true, если достигнут максимальный размер.
        /// </summary>
        public bool Grow(double areaFactor, float maxRadius)
        {
            float r = Radius * (float)Math.Sqrt(areaFactor);
            if (r >= maxRadius) r = maxRadius;
            Radius = r;
            Level++;
            return r >= maxRadius;
        }

        /// <summary>Превращение в одноклеточное (столкновение с «плохой» клеткой).</summary>
        public void ResetToSingle()
        {
            Radius = StartRadius;
            Level = 0;
        }
    }

    /// <summary>
    /// Блуждающая клетка. Движется случайным образом (случайное блуждание с плавным
    /// поворотом) и отражается от границ поля. Реакция на столкновение с персонажем
    /// определяется потомками (полиморфизм): <see cref="Interact"/>.
    /// </summary>
    public abstract class WanderingCell : Cell
    {
        private readonly Random _rnd;
        private float _heading;
        private readonly float _speedFactor;

        /// <summary>Фаза для анимации (у каждой клетки своя).</summary>
        public float Phase { get; private set; }

        protected WanderingCell(Random rnd, float x, float y, float radius)
        {
            _rnd = rnd;
            X = x;
            Y = y;
            Radius = radius;
            _heading = (float)(rnd.NextDouble() * Math.PI * 2);
            _speedFactor = 0.6f + (float)rnd.NextDouble() * 0.8f;
            Phase = (float)(rnd.NextDouble() * Math.PI * 2);
        }

        /// <summary>Один шаг блуждания: поворот на случайный угол, движение вперёд, отражение от стен.</summary>
        public void Update(float dt, float baseSpeed, float width, float height)
        {
            _heading += (float)(_rnd.NextDouble() - 0.5) * 6f * dt * 3f;

            float step = baseSpeed * _speedFactor * dt;
            X += (float)Math.Cos(_heading) * step;
            Y += (float)Math.Sin(_heading) * step;

            if (X < Radius) { X = Radius; _heading = (float)Math.PI - _heading; }
            if (X > width - Radius) { X = width - Radius; _heading = (float)Math.PI - _heading; }
            if (Y < Radius) { Y = Radius; _heading = -_heading; }
            if (Y > height - Radius) { Y = height - Radius; _heading = -_heading; }
        }

        /// <summary>Что происходит при столкновении с персонажем.</summary>
        public abstract void Interact(GameSession session);
    }

    /// <summary>Обычная («хорошая») клетка: организм вырастает в N раз.</summary>
    public sealed class GoodCell : WanderingCell
    {
        public GoodCell(Random rnd, float x, float y, float radius) : base(rnd, x, y, radius) { }

        public override CellKind Kind
        {
            get { return CellKind.Good; }
        }

        public override void Interact(GameSession session)
        {
            session.OnPlayerGrow();
        }
    }

    /// <summary>«Плохая» клетка: превращает организм в одноклеточное.</summary>
    public sealed class BadCell : WanderingCell
    {
        public BadCell(Random rnd, float x, float y, float radius) : base(rnd, x, y, radius) { }

        public override CellKind Kind
        {
            get { return CellKind.Bad; }
        }

        public override void Interact(GameSession session)
        {
            session.OnPlayerReset();
        }
    }
}
