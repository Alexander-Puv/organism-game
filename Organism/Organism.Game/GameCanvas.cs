using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Organism.Core;

namespace Organism.Game
{
    /// <summary>
    /// Элемент управления, на котором рисуется игровое поле. Двойная буферизация убирает мерцание;
    /// нажатые клавиши запоминаются в множестве, поэтому движение плавное и по диагонали.
    /// </summary>
    public sealed class GameCanvas : Control
    {
        private readonly HashSet<Keys> _pressed = new HashSet<Keys>();

        public GameSession Session { get; set; }
        public Settings Settings { get; set; }
        public float AnimationTime { get; set; }

        public GameCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            DoubleBuffered = true;
        }

        /// <summary>Горизонтальная составляющая управления: -1, 0 или 1.</summary>
        public float DirX
        {
            get { return (Held(Keys.Right, Keys.D) ? 1f : 0f) - (Held(Keys.Left, Keys.A) ? 1f : 0f); }
        }

        /// <summary>Вертикальная составляющая управления: -1, 0 или 1.</summary>
        public float DirY
        {
            get { return (Held(Keys.Down, Keys.S) ? 1f : 0f) - (Held(Keys.Up, Keys.W) ? 1f : 0f); }
        }

        private bool Held(Keys a, Keys b)
        {
            return _pressed.Contains(a) || _pressed.Contains(b);
        }

        // Стрелки по умолчанию используются для навигации по элементам формы — перехватываем их.
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                    return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            _pressed.Add(e.KeyCode);
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            _pressed.Remove(e.KeyCode);
            base.OnKeyUp(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            _pressed.Clear(); // иначе персонаж «залипает» при потере фокуса
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Session == null || Settings == null)
            {
                base.OnPaint(e);
                return;
            }
            GameRenderer.Draw(e.Graphics, Session, Settings.Theme, Settings, AnimationTime);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Session != null) Session.Resize(ClientSize.Width, ClientSize.Height);
            Invalidate();
        }
    }
}
