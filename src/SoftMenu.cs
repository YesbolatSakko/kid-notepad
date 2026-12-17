using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// The right-click menu, drawn by the app itself: a rounded card with a soft shadow,
    /// in the same paper / brown / pastel style as the rest of the app.
    /// It is a child control of the window, so it can never fall behind it.
    /// </summary>
    internal sealed class SoftMenu : Control
    {
        private sealed class Item
        {
            public string Text;
            public Action Action;
            public Color Dot;
            public RectangleF Bounds;
        }

        /// <summary>A small pill in the language row at the bottom (EN, KZ, RU...).</summary>
        private sealed class Chip
        {
            public string Text;
            public bool Selected;
            public bool Dimmed;     // no translation yet
            public Action Action;
            public RectangleF Bounds;
        }

        private const int ChipBase = 1000;   // hit-test numbers for chips start here

        private readonly List<Item> _items = new List<Item>();
        private readonly List<Chip> _chips = new List<Chip>();
        private readonly Font _font;
        private readonly Font _chipFont;
        private float _separatorY;
        private Bitmap _backdrop;   // what was on screen behind the menu (for the shadow/corners)
        private RectangleF _card;
        private int _hover = -1;

        public SoftMenu()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Visible = false;
            _font = Theme.UiFont(19f);
            _chipFont = Theme.UiFont(14f);
            Cursor = Cursors.Hand;
        }

        public bool IsOpen { get { return Visible; } }

        public void Add(string text, Color dot, Action action)
        {
            _items.Add(new Item { Text = text, Dot = dot, Action = action });
        }

        /// <summary>Adds a pill to the one-line row at the bottom of the menu.</summary>
        public void AddChip(string text, bool selected, bool dimmed, Action action)
        {
            _chips.Add(new Chip { Text = text, Selected = selected, Dimmed = dimmed, Action = action });
        }

        public void ClearItems()
        {
            _items.Clear();
            _chips.Clear();
        }

        /// <summary>Opens the menu with its top-left corner near <paramref name="at"/> (host client coordinates).</summary>
        public void Open(Point at)
        {
            Control host = Parent;
            int margin = Theme.S(16);           // room for the shadow
            int padY = Theme.S(10);
            int itemH = Theme.S(54);
            int dot = Theme.S(12);
            int textW = 0;
            foreach (var it in _items)
                textW = Math.Max(textW, TextRenderer.MeasureText(it.Text, _font).Width);
            int cardW = Theme.S(22) + dot + Theme.S(16) + textW + Theme.S(34);

            // The chip row: pills of equal width, side by side.
            int chipH = Theme.S(34), chipGap = Theme.S(6), chipPad = Theme.S(12);
            int chipW = 0;
            foreach (var c in _chips)
                chipW = Math.Max(chipW, TextRenderer.MeasureText(c.Text, _chipFont).Width + Theme.S(18));
            int rowH = _chips.Count > 0 ? Theme.S(10) + chipH + Theme.S(4) : 0;
            if (_chips.Count > 0)
                cardW = Math.Max(cardW, chipPad * 2 + _chips.Count * chipW + (_chips.Count - 1) * chipGap);
            int cardH = padY * 2 + itemH * _items.Count + rowH;

            var size = new Size(cardW + margin * 2, cardH + margin * 2);
            int x = Math.Max(0, Math.Min(at.X - margin, host.ClientSize.Width - size.Width));
            int y = Math.Max(0, Math.Min(at.Y - margin, host.ClientSize.Height - size.Height));
            Bounds = new Rectangle(new Point(x, y), size);
            _card = new RectangleF(margin, margin, cardW, cardH);

            float top = _card.Y + padY;
            foreach (var it in _items)
            {
                it.Bounds = new RectangleF(_card.X + Theme.S(6), top, _card.Width - Theme.S(12), itemH);
                top += itemH;
            }
            _separatorY = top + Theme.S(4);
            if (_chips.Count > 0)
            {
                // Stretch the pills to fill the row evenly.
                float inner = cardW - chipPad * 2;
                float w = (inner - (_chips.Count - 1) * chipGap) / _chips.Count;
                float cx = _card.X + chipPad, cy = top + Theme.S(10);
                foreach (var c in _chips)
                {
                    c.Bounds = new RectangleF(cx, cy, w, chipH);
                    cx += w + chipGap;
                }
            }

            // Remember what is behind the menu, so the rounded corners and shadow blend in.
            if (_backdrop != null) _backdrop.Dispose();
            _backdrop = new Bitmap(Width, Height);
            using (var g = Graphics.FromImage(_backdrop))
                g.CopyFromScreen(host.PointToScreen(Location), Point.Empty, Size);

            _hover = -1;
            Visible = true;
            BringToFront();
        }

        public void Close()
        {
            Visible = false;
            if (_backdrop != null) { _backdrop.Dispose(); _backdrop = null; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (_backdrop != null) g.DrawImageUnscaled(_backdrop, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float radius = Theme.S(18);
            Theme.DrawSoftShadow(g, _card, radius, Theme.S(12));
            using (var path = Theme.RoundRect(_card, radius))
            using (var fill = new SolidBrush(Theme.Surface))
            using (var border = new Pen(Theme.Line, Math.Max(1f, Theme.Scale)))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (i == _hover)
                {
                    using (var path = Theme.RoundRect(it.Bounds, Theme.S(12)))
                    using (var b = new SolidBrush(Theme.SurfaceHover))
                        g.FillPath(b, path);
                }
                float d = Theme.S(12);
                float dx = it.Bounds.X + Theme.S(16);
                float dy = it.Bounds.Y + (it.Bounds.Height - d) / 2;
                using (var b = new SolidBrush(it.Dot)) g.FillEllipse(b, dx, dy, d, d);

                var textRect = Rectangle.Round(new RectangleF(dx + d + Theme.S(16), it.Bounds.Y,
                    it.Bounds.Right - (dx + d + Theme.S(16)), it.Bounds.Height));
                TextRenderer.DrawText(g, it.Text, _font, textRect, Theme.Ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            }

            if (_chips.Count == 0) return;
            using (var line = new Pen(Theme.Line, Math.Max(1f, Theme.Scale)))
                g.DrawLine(line, _card.X + Theme.S(16), _separatorY, _card.Right - Theme.S(16), _separatorY);
            for (int i = 0; i < _chips.Count; i++)
            {
                var c = _chips[i];
                bool hover = _hover == ChipBase + i;
                if (c.Selected || hover)
                {
                    using (var path = Theme.RoundRect(c.Bounds, c.Bounds.Height / 2))
                    using (var b = new SolidBrush(c.Selected ? Theme.Line : Theme.SurfaceHover))
                        g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, c.Text, _chipFont, Rectangle.Round(c.Bounds),
                    c.Dimmed ? Theme.InkSoft : Theme.Ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTest(e.Location);
            if (h != _hover) { _hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int h = HitTest(e.Location);
            if (h < 0) return;
            var action = h >= ChipBase ? _chips[h - ChipBase].Action : _items[h].Action;
            Close();
            action();
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Bounds.Contains(p)) return i;
            for (int i = 0; i < _chips.Count; i++)
                if (_chips[i].Bounds.Contains(p)) return ChipBase + i;
            return -1;
        }
    }
}
