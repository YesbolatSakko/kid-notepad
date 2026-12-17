using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// A paper sheet to draw on with the mouse, touchpad, touch screen or pen.
    /// Strokes go straight into a bitmap, so drawing stays fast however much is drawn.
    /// </summary>
    internal sealed class DrawingCanvas : Control
    {
        // ----- Undo / redo -----
        // The sheet is split into squares ("tiles"). Before a stroke first touches a
        // tile, a copy of that tile is kept. One undo step = the tiles one stroke
        // (or one Clear) changed. Undoing swaps them back, which also makes the redo step.
        private const int Tile = 128;
        private const int MaxSteps = 60;
        private const long MaxHistoryBytes = 200L * 1024 * 1024;   // ~200 MB at most

        private sealed class Step
        {
            public readonly Dictionary<Point, Bitmap> Tiles = new Dictionary<Point, Bitmap>();
            public long Bytes;
            public void Dispose() { foreach (var b in Tiles.Values) b.Dispose(); Tiles.Clear(); }
        }

        private readonly LinkedList<Step> _undo = new LinkedList<Step>();   // newest last
        private readonly Stack<Step> _redo = new Stack<Step>();
        private Step _current;      // the stroke being drawn right now
        private long _historyBytes;

        private Bitmap _sheet;
        private bool _drawing;
        private PointF _last;
        private IntPtr _cursorIcon = IntPtr.Zero;

        private Color _color = Theme.Palette[0];
        private float _size = 18f;
        private bool _eraser;

        public DrawingCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
            BackColor = Theme.Paper;
        }

        public Color BrushColor { get { return _color; } set { _color = value; UpdateCursor(); } }
        public float BrushSize { get { return _size; } set { _size = value; UpdateCursor(); } }
        public bool Eraser { get { return _eraser; } set { _eraser = value; UpdateCursor(); } }

        public void ClearSheet()
        {
            if (_sheet == null) return;
            BeginStep();
            Remember(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
            using (var g = Graphics.FromImage(_sheet)) g.Clear(Theme.Paper);
            EndStep();
            Invalidate();
        }

        public void Undo()
        {
            if (_drawing || _undo.Count == 0) return;
            var step = _undo.Last.Value;
            _undo.RemoveLast();
            Swap(step);
            _redo.Push(step);
        }

        public void Redo()
        {
            if (_drawing || _redo.Count == 0) return;
            var step = _redo.Pop();
            Swap(step);
            _undo.AddLast(step);
        }

        private void BeginStep()
        {
            if (_current != null) EndStep();
            _current = new Step();
        }

        /// <summary>Keeps a copy of every tile in <paramref name="area"/> not yet kept for this step.</summary>
        private void Remember(Rectangle area)
        {
            if (_current == null || _sheet == null) return;
            area.Intersect(new Rectangle(0, 0, _sheet.Width, _sheet.Height));
            if (area.Width <= 0 || area.Height <= 0) return;
            for (int ty = area.Top / Tile; ty <= (area.Bottom - 1) / Tile; ty++)
                for (int tx = area.Left / Tile; tx <= (area.Right - 1) / Tile; tx++)
                {
                    var key = new Point(tx, ty);
                    if (_current.Tiles.ContainsKey(key)) continue;
                    var r = TileRect(key);
                    _current.Tiles[key] = _sheet.Clone(r, _sheet.PixelFormat);
                    _current.Bytes += (long)r.Width * r.Height * 4;
                }
        }

        private void EndStep()
        {
            var step = _current;
            _current = null;
            if (step == null || step.Tiles.Count == 0) return;

            // A new drawing makes the old "redo" steps meaningless.
            while (_redo.Count > 0) { var r = _redo.Pop(); _historyBytes -= r.Bytes; r.Dispose(); }

            _undo.AddLast(step);
            _historyBytes += step.Bytes;
            while (_undo.Count > 1 && (_undo.Count > MaxSteps || _historyBytes > MaxHistoryBytes))
            {
                var old = _undo.First.Value;
                _undo.RemoveFirst();
                _historyBytes -= old.Bytes;
                old.Dispose();
            }
        }

        /// <summary>Puts the kept tiles on the sheet, keeping what was there instead.</summary>
        private void Swap(Step step)
        {
            EnsureSheet();
            var keys = new List<Point>(step.Tiles.Keys);
            using (var g = Graphics.FromImage(_sheet))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                foreach (var key in keys)
                {
                    var kept = step.Tiles[key];
                    var r = new Rectangle(key.X * Tile, key.Y * Tile, kept.Width, kept.Height);
                    var now = _sheet.Clone(r, _sheet.PixelFormat);
                    g.DrawImage(kept, r, new Rectangle(0, 0, r.Width, r.Height), GraphicsUnit.Pixel);
                    kept.Dispose();
                    step.Tiles[key] = now;
                    Invalidate(r);
                }
            }
        }

        private Rectangle TileRect(Point key)
        {
            var r = new Rectangle(key.X * Tile, key.Y * Tile, Tile, Tile);
            r.Intersect(new Rectangle(0, 0, _sheet.Width, _sheet.Height));
            return r;
        }

        /// <summary>A copy of what is visible on the sheet right now.</summary>
        public Bitmap Snapshot()
        {
            EnsureSheet();
            return _sheet.Clone(new Rectangle(0, 0, Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height)),
                _sheet.PixelFormat);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            EnsureSheet();
        }

        private void EnsureSheet()
        {
            int w = Math.Max(1, ClientSize.Width), h = Math.Max(1, ClientSize.Height);
            if (_sheet != null && _sheet.Width >= w && _sheet.Height >= h) return;
            var bigger = new Bitmap(Math.Max(w, _sheet == null ? 0 : _sheet.Width),
                                    Math.Max(h, _sheet == null ? 0 : _sheet.Height));
            using (var g = Graphics.FromImage(bigger))
            {
                g.Clear(Theme.Paper);
                if (_sheet != null) g.DrawImageUnscaled(_sheet, 0, 0);
            }
            if (_sheet != null) _sheet.Dispose();
            _sheet = bigger;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureSheet();
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.DrawImage(_sheet, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _drawing = true;
            BeginStep();
            _last = e.Location;
            Stroke(_last, _last);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_drawing) return;
            PointF p = e.Location;
            Stroke(_last, p);
            _last = p;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _drawing)
            {
                _drawing = false;
                EndStep();
            }
        }

        /// <summary>If the mouse is taken away mid-stroke, the stroke still becomes one undo step.</summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_drawing && !Capture)
            {
                _drawing = false;
                EndStep();
            }
        }

        private void Stroke(PointF a, PointF b)
        {
            EnsureSheet();
            Color c = _eraser ? Theme.Paper : _color;
            float w = _eraser ? _size * 1.6f : _size;
            var area = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
            area.Inflate(w / 2 + 3, w / 2 + 3);
            Remember(Rectangle.Round(area));   // keep the old look of these tiles for undo
            using (var g = Graphics.FromImage(_sheet))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (a == b)
                {
                    using (var br = new SolidBrush(c)) g.FillEllipse(br, a.X - w / 2, a.Y - w / 2, w, w);
                }
                else
                {
                    using (var pen = new Pen(c, w))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;
                        g.DrawLine(pen, a, b);
                    }
                }
            }
            var dirty = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
            dirty.Inflate(w / 2 + 3, w / 2 + 3);
            Invalidate(Rectangle.Round(dirty));
        }

        /// <summary>The mouse pointer becomes a ring the size of the brush.</summary>
        private void UpdateCursor()
        {
            float w = _eraser ? _size * 1.6f : _size;
            int d = (int)Math.Max(Theme.S(10), Math.Min(w, 250));
            int box = d + 4;
            if ((box & 1) == 1) box++;
            using (var bmp = new Bitmap(box, box))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var r = new RectangleF((box - d) / 2f, (box - d) / 2f, d - 1, d - 1);
                    using (var light = new Pen(Color.FromArgb(220, Color.White), 3f)) g.DrawEllipse(light, r);
                    using (var dark = new Pen(_eraser ? Theme.InkSoft : Theme.Ink, 1.4f)) g.DrawEllipse(dark, r);
                    if (!_eraser)
                    {
                        float c = Theme.S(4);
                        using (var dot = new SolidBrush(_color))
                            g.FillEllipse(dot, box / 2f - c / 2, box / 2f - c / 2, c, c);
                    }
                }
                IntPtr icon = bmp.GetHicon(); // icons used as cursors point at their center
                Cursor = new Cursor(icon);
                if (_cursorIcon != IntPtr.Zero) Native.DestroyIcon(_cursorIcon);
                _cursorIcon = icon;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (_cursorIcon != IntPtr.Zero) { Native.DestroyIcon(_cursorIcon); _cursorIcon = IntPtr.Zero; }
            if (disposing)
            {
                if (_sheet != null) _sheet.Dispose();
                foreach (var st in _undo) st.Dispose();
                foreach (var st in _redo) st.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
