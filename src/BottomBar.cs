using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// The strip at the bottom of the window.
    ///  - In drawing mode: a rounded tool tray with pastel colors, an eraser and a brush-size slider.
    ///  - Always: a quiet status text on the right (keyboard language, "Saved to Pictures").
    /// </summary>
    internal sealed class BottomBar : Control
    {
        private const float MinSize = 4f, MaxSize = 90f;

        private readonly Font _statusFont;
        private bool _toolsVisible;
        private string _status = "", _statusShort = "";

        private int _color;
        private bool _eraser;
        private float _sizeValue = 0.2f;      // 0..1 along the slider
        private bool _draggingSlider;

        // Layout (computed in DoLayout)
        private RectangleF _tray;
        private readonly RectangleF[] _swatches = new RectangleF[Theme.Palette.Length];
        private RectangleF _eraserBox, _track, _preview;

        /// <summary>Raised when the color, eraser or brush size changes.</summary>
        public event Action ToolsChanged;

        public BottomBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Paper;
            Dock = DockStyle.Bottom;
            _statusFont = Theme.UiFont(13f);
            Height = Theme.S(56);
        }

        public bool ToolsVisible
        {
            get { return _toolsVisible; }
            set { _toolsVisible = value; Height = value ? Theme.S(112) : Theme.S(56); DoLayout(); Invalidate(); }
        }

        public string Status
        {
            get { return _status; }
            set { _status = value ?? ""; _statusShort = _status; Invalidate(); }
        }

        /// <summary>Shows a status text, with a shorter version for when space is tight.</summary>
        public void SetStatus(string text, string shortText)
        {
            _status = text ?? "";
            _statusShort = shortText ?? _status;
            Invalidate();
        }

        public Color SelectedColor { get { return Theme.Palette[_color]; } }
        public bool EraserOn { get { return _eraser; } }
        public float BrushSize { get { return Theme.Scale * (MinSize + (MaxSize - MinSize) * _sizeValue * _sizeValue); } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DoLayout();
        }

        private void DoLayout()
        {
            float sw = Theme.S(40), gap = Theme.S(12), pad = Theme.S(22);
            float trackW = Theme.S(190), previewW = Theme.S(60), sep = Theme.S(26);
            float width = pad + Theme.Palette.Length * sw + (Theme.Palette.Length - 1) * gap
                        + sep + sw + sep + trackW + Theme.S(18) + previewW + pad;
            float height = Theme.S(80);
            _tray = new RectangleF((Width - width) / 2f, (Height - height) / 2f - Theme.S(4), width, height);

            float x = _tray.X + pad, cy = _tray.Y + height / 2f;
            for (int i = 0; i < _swatches.Length; i++)
            {
                _swatches[i] = new RectangleF(x, cy - sw / 2, sw, sw);
                x += sw + gap;
            }
            x += sep - gap;
            _eraserBox = new RectangleF(x, cy - sw / 2, sw, sw);
            x += sw + sep;
            _track = new RectangleF(x, cy - Theme.S(4), trackW, Theme.S(8));
            x += trackW + Theme.S(18);
            _preview = new RectangleF(x, cy - previewW / 2, previewW, previewW);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Paper);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_toolsVisible) PaintTools(g);

            if (_status.Length > 0)
            {
                var r = new Rectangle(0, 0, Width - Theme.S(32), Height - Theme.S(6));
                if (_toolsVisible) r = Rectangle.FromLTRB((int)_tray.Right + Theme.S(24), 0, r.Right, r.Bottom);
                string text = _status;
                if (TextRenderer.MeasureText(text, _statusFont).Width > r.Width) text = _statusShort;
                TextRenderer.DrawText(g, text, _statusFont, r, Theme.InkSoft,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                    TextFormatFlags.EndEllipsis);
            }
        }

        private void PaintTools(Graphics g)
        {
            float radius = _tray.Height / 2;
            Theme.DrawSoftShadow(g, _tray, radius, Theme.S(10));
            using (var path = Theme.RoundRect(_tray, radius))
            using (var fill = new SolidBrush(Theme.Surface))
            using (var border = new Pen(Theme.Line, Math.Max(1f, Theme.Scale)))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            // Color dots
            for (int i = 0; i < _swatches.Length; i++)
            {
                var r = _swatches[i];
                if (i == _color && !_eraser) DrawSelectionRing(g, r);
                using (var b = new SolidBrush(Theme.Palette[i])) g.FillEllipse(b, r);
            }

            // Thin separators
            using (var sep = new Pen(Theme.Line, Math.Max(1f, Theme.Scale)))
            {
                float midA = (_swatches[_swatches.Length - 1].Right + _eraserBox.Left) / 2;
                float midB = (_eraserBox.Right + _track.Left) / 2;
                float top = _tray.Y + Theme.S(20), bottom = _tray.Bottom - Theme.S(20);
                g.DrawLine(sep, midA, top, midA, bottom);
                g.DrawLine(sep, midB, top, midB, bottom);
            }

            // Eraser
            if (_eraser) DrawSelectionRing(g, _eraserBox);
            DrawEraserIcon(g, _eraserBox);

            // Size slider
            using (var path = Theme.RoundRect(_track, _track.Height / 2))
            using (var b = new SolidBrush(Theme.SurfaceHover))
                g.FillPath(b, path);
            float knobX = _track.X + _track.Width * _sizeValue;
            var filled = new RectangleF(_track.X, _track.Y, Math.Max(_track.Height, knobX - _track.X), _track.Height);
            using (var path = Theme.RoundRect(filled, _track.Height / 2))
            using (var b = new SolidBrush(Color.FromArgb(200, 182, 166)))
                g.FillPath(b, path);
            float k = Theme.S(28);
            var knob = new RectangleF(knobX - k / 2, _track.Y + _track.Height / 2 - k / 2, k, k);
            Theme.DrawSoftShadow(g, knob, k / 2, Theme.S(4));
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knob);
            using (var p = new Pen(Theme.Line, Math.Max(1f, Theme.Scale))) g.DrawEllipse(p, knob);

            // Brush preview: a dot as big as the brush (capped to fit)
            float d = Math.Min(BrushSize * (_eraser ? 1.6f : 1f), _preview.Width - Theme.S(4));
            d = Math.Max(d, Theme.S(4));
            var dot = new RectangleF(_preview.X + (_preview.Width - d) / 2, _preview.Y + (_preview.Height - d) / 2, d, d);
            if (_eraser)
            {
                using (var p = new Pen(Theme.InkSoft, Math.Max(1.5f, Theme.Scale * 1.5f)) { DashStyle = DashStyle.Dot })
                    g.DrawEllipse(p, dot);
            }
            else
            {
                using (var b = new SolidBrush(SelectedColor)) g.FillEllipse(b, dot);
            }
        }

        private void DrawSelectionRing(Graphics g, RectangleF r)
        {
            float o = Theme.S(5);
            var ring = RectangleF.Inflate(r, o, o);
            using (var p = new Pen(Theme.Ink, Math.Max(2f, Theme.Scale * 2.2f))) g.DrawEllipse(p, ring);
        }

        /// <summary>A small tilted two-tone eraser.</summary>
        private void DrawEraserIcon(Graphics g, RectangleF r)
        {
            var state = g.Save();
            g.TranslateTransform(r.X + r.Width / 2, r.Y + r.Height / 2);
            g.RotateTransform(-35);
            float w = r.Width * 0.82f, h = r.Height * 0.44f;
            var body = new RectangleF(-w / 2, -h / 2, w, h);
            var tip = new RectangleF(-w / 2, -h / 2, w * 0.42f, h);
            using (var path = Theme.RoundRect(body, h * 0.3f))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                g.SetClip(path);
                using (var b = new SolidBrush(Theme.Palette[1])) g.FillRectangle(b, tip);
                g.ResetClip();
                using (var p = new Pen(Theme.InkSoft, Math.Max(1.5f, Theme.Scale * 1.6f))) g.DrawPath(p, path);
            }
            g.Restore(state);
        }

        // ---- Mouse ----
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_toolsVisible || e.Button != MouseButtons.Left) return;

            for (int i = 0; i < _swatches.Length; i++)
            {
                if (Hit(_swatches[i], e.Location))
                {
                    _color = i;
                    _eraser = false;
                    Changed();
                    return;
                }
            }
            if (Hit(_eraserBox, e.Location))
            {
                _eraser = !_eraser;
                Changed();
                return;
            }
            var sliderArea = RectangleF.Inflate(_track, Theme.S(16), Theme.S(22));
            if (sliderArea.Contains(e.Location))
            {
                _draggingSlider = true;
                SetSlider(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_draggingSlider) { SetSlider(e.X); return; }
            if (!_toolsVisible) { Cursor = Cursors.Default; return; }
            bool overSomething = Hit(_eraserBox, e.Location) || RectangleF.Inflate(_track, Theme.S(16), Theme.S(22)).Contains(e.Location);
            foreach (var s in _swatches) overSomething |= Hit(s, e.Location);
            Cursor = overSomething ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _draggingSlider = false;
        }

        private void SetSlider(int x)
        {
            _sizeValue = Math.Max(0f, Math.Min(1f, (x - _track.X) / _track.Width));
            Changed();
        }

        private static bool Hit(RectangleF r, Point p)
        {
            return RectangleF.Inflate(r, Theme.S(6), Theme.S(6)).Contains(p);
        }

        private void Changed()
        {
            Invalidate();
            var h = ToolsChanged;
            if (h != null) h();
        }
    }
}
