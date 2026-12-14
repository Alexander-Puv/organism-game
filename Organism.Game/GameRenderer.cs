using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Organism.Core;

namespace Organism.Game
{
    /// <summary>
    /// Отрисовка игрового поля средствами GDI+: сетка, клетки (мембрана с градиентом и ядро),
    /// «плохие» клетки с шипами, персонаж с глазами, полупрозрачные экраны паузы и конца игры.
    /// Класс статический и рисует на любом Graphics, поэтому его можно использовать и для Bitmap.
    /// </summary>
    public static class GameRenderer
    {
        public static void Draw(Graphics g, GameSession session, Theme theme, Settings settings, float time)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(theme.Background);

            if (settings.ShowGrid) DrawGrid(g, session, theme);

            foreach (WanderingCell c in session.Cells)
            {
                if (c.Kind == CellKind.Bad) DrawBadCell(g, c, theme, time);
                else DrawGoodCell(g, c, theme, time);
            }

            DrawPlayer(g, session.Player, theme, time);
            DrawOverlay(g, session, theme);
        }

        private static void DrawGrid(Graphics g, GameSession s, Theme t)
        {
            using (Pen pen = new Pen(t.Grid, 1f))
            {
                const int step = 40;
                for (float x = step; x < s.Width; x += step) g.DrawLine(pen, x, 0, x, s.Height);
                for (float y = step; y < s.Height; y += step) g.DrawLine(pen, 0, y, s.Width, y);
            }
        }

        // ---- «хорошая» клетка: круглая мембрана + ядро ----
        private static void DrawGoodCell(Graphics g, WanderingCell c, Theme t, float time)
        {
            FillBody(g, c.X, c.Y, c.Radius, t.GoodEdge, t.GoodCenter);
            DrawNucleus(g, c.X, c.Y, c.Radius, t.GoodNucleus, time + c.Phase);
        }

        // ---- «плохая» клетка: пульсирующий шипастый контур + тёмное ядро ----
        private static void DrawBadCell(Graphics g, WanderingCell c, Theme t, float time)
        {
            const int spikes = 12;
            float pulse = 1f + 0.12f * (float)Math.Sin(time * 5f + c.Phase);
            PointF[] pts = new PointF[spikes * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                double a = Math.PI * 2 * i / pts.Length + time * 0.6 + c.Phase;
                float rr = (i % 2 == 0) ? c.Radius * 1.45f * pulse : c.Radius * 0.9f;
                pts[i] = new PointF(c.X + (float)Math.Cos(a) * rr, c.Y + (float)Math.Sin(a) * rr);
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(pts);
                using (PathGradientBrush br = new PathGradientBrush(path))
                {
                    br.CenterColor = t.BadCenter;
                    br.SurroundColors = new Color[] { t.BadEdge };
                    g.FillPath(br, path);
                }
                using (Pen pen = new Pen(Darken(t.BadEdge), Math.Max(1f, c.Radius * 0.08f)))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
            }

            float nr = c.Radius * 0.42f;
            using (Brush br = new SolidBrush(t.BadNucleus))
                g.FillEllipse(br, c.X - nr, c.Y - nr, nr * 2, nr * 2);
        }

        // ---- персонаж: крупная клетка с двойной мембраной, ядром и глазами ----
        private static void DrawPlayer(Graphics g, PlayerCell p, Theme t, float time)
        {
            float r = p.Radius;

            // внешнее «свечение»
            using (Brush glow = new SolidBrush(Color.FromArgb(50, t.PlayerEdge)))
                g.FillEllipse(glow, p.X - r * 1.25f, p.Y - r * 1.25f, r * 2.5f, r * 2.5f);

            FillBody(g, p.X, p.Y, r, t.PlayerEdge, t.PlayerCenter);

            // внутренняя мембрана
            using (Pen pen = new Pen(Color.FromArgb(120, Color.White), Math.Max(1f, r * 0.05f)))
                g.DrawEllipse(pen, p.X - r * 0.82f, p.Y - r * 0.82f, r * 1.64f, r * 1.64f);

            DrawNucleus(g, p.X, p.Y + r * 0.12f, r * 1.1f, t.PlayerNucleus, time);

            // глаза
            float ex = r * 0.36f, ey = -r * 0.34f, er = Math.Max(2f, r * 0.17f);
            using (Brush white = new SolidBrush(Color.White))
            using (Brush black = new SolidBrush(Color.FromArgb(20, 20, 30)))
            {
                g.FillEllipse(white, p.X - ex - er, p.Y + ey - er, er * 2, er * 2);
                g.FillEllipse(white, p.X + ex - er, p.Y + ey - er, er * 2, er * 2);
                float pr = er * 0.5f;
                g.FillEllipse(black, p.X - ex - pr, p.Y + ey - pr, pr * 2, pr * 2);
                g.FillEllipse(black, p.X + ex - pr, p.Y + ey - pr, pr * 2, pr * 2);
            }
        }

        private static void FillBody(Graphics g, float cx, float cy, float r, Color edge, Color center)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                using (PathGradientBrush br = new PathGradientBrush(path))
                {
                    br.CenterPoint = new PointF(cx - r * 0.25f, cy - r * 0.25f);
                    br.CenterColor = center;
                    br.SurroundColors = new Color[] { edge };
                    g.FillPath(br, path);
                }
                using (Pen pen = new Pen(Darken(edge), Math.Max(1f, r * 0.08f)))
                    g.DrawPath(pen, path);
            }
        }

        private static void DrawNucleus(Graphics g, float cx, float cy, float r, Color color, float phase)
        {
            float nr = r * 0.34f;
            float ox = (float)Math.Cos(phase * 1.3f) * r * 0.12f;
            float oy = (float)Math.Sin(phase * 1.7f) * r * 0.12f;
            using (Brush br = new SolidBrush(Color.FromArgb(200, color)))
                g.FillEllipse(br, cx - nr + ox, cy - nr + oy + r * 0.12f, nr * 2, nr * 2);
        }

        // ---- экраны паузы и конца раунда ----
        private static void DrawOverlay(Graphics g, GameSession s, Theme t)
        {
            string title = null, hint = null;
            switch (s.State)
            {
                case GameState.Paused:
                    title = "ПАУЗА";
                    hint = "Пробел или P — продолжить";
                    break;
                case GameState.Won:
                    title = "ПОБЕДА!";
                    hint = "Организм достиг максимального размера. Очки: " + s.Score + "\nF2 — новая игра";
                    break;
                case GameState.TimeUp:
                    title = "ВРЕМЯ ВЫШЛО";
                    hint = "Очки: " + s.Score + "\nF2 — новая игра";
                    break;
            }
            if (title == null) return;

            using (Brush shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillRectangle(shade, 0, 0, s.Width, s.Height);

            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (Font big = new Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font small = new Font("Segoe UI", 18f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush white = new SolidBrush(Color.White))
                {
                    g.DrawString(title, big, white, new RectangleF(0, s.Height / 2f - 70, s.Width, 60), sf);
                    g.DrawString(hint, small, white, new RectangleF(0, s.Height / 2f - 5, s.Width, 70), sf);
                }
            }
        }

        private static Color Darken(Color c)
        {
            return Color.FromArgb(c.A, (int)(c.R * 0.65), (int)(c.G * 0.65), (int)(c.B * 0.65));
        }
    }
}
