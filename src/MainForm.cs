using System;
using System.Drawing;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// The full-screen, always-on-top window. Two pages:
    ///  - Write: one big text area.
    ///  - Draw:  a sheet to draw on, with a tool tray at the bottom.
    /// Right click anywhere opens the soft menu (switch page, clear, save picture).
    /// </summary>
    internal sealed class MainForm : Form, IMessageFilter
    {
        private readonly Panel _writePage;
        private readonly TextBox _text;
        private readonly DrawingCanvas _canvas;
        private readonly BottomBar _bar;
        private readonly SoftMenu _menu;

        private readonly KeyboardLanguages _languages = new KeyboardLanguages();
        private readonly KeyboardHook _hook = new KeyboardHook();
        private readonly AccessibilityGuard _accessibility = new AccessibilityGuard();
        private readonly KeyRouter _router;
        private readonly TypingReactor _typing;
        private readonly Timer _keepInFront;
        private readonly Timer _clearStatus;

        private bool _drawMode;
        private bool _swallowLeftUp;

        public MainForm()
        {
            Text = "Kid Notepad";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Theme.Paper;
            KeyPreview = false;

            _text = new TextBox
            {
                Multiline = true,
                WordWrap = true,
                ScrollBars = ScrollBars.None,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Paper,
                ForeColor = Theme.Ink,
                Font = Theme.TextFont(56f),
                Dock = DockStyle.Fill,
                AllowDrop = false,
                ShortcutsEnabled = false,   // no built-in copy/paste/undo shortcuts
                HideSelection = false,
            };
            _writePage = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Paper,
                Padding = new Padding(Theme.S(64), Theme.S(48), Theme.S(64), 0),
            };
            _writePage.Controls.Add(_text);

            _canvas = new DrawingCanvas { Dock = DockStyle.Fill, Visible = false };
            _bar = new BottomBar();
            _menu = new SoftMenu();

            Controls.Add(_bar);
            Controls.Add(_writePage);
            Controls.Add(_canvas);
            Controls.Add(_menu);
            _writePage.BringToFront();
            _canvas.BringToFront();
            _menu.BringToFront();

            _bar.ToolsChanged += ApplyTools;
            ApplyTools();

            _clearStatus = new Timer { Interval = 2500 };
            _clearStatus.Tick += delegate { _clearStatus.Stop(); _bar.Status = ""; };
            _languages.Changed += delegate { ShowStatus(_languages.NameOf(_languages.Current)); };

            var exit = new TripleEscapeExit(Close);
            _router = new KeyRouter(exit);
            _typing = new TypingReactor(_text, _languages);
            _router.AddReactor(new LanguageSwitchReactor(_languages));
            _router.AddReactor(_typing);
            // Later: _router.AddReactor(new SynthReactor(...));

            _hook.KeyEvent += _router.Handle;

            // If something (a touchpad gesture, a notification) takes the focus, take it back.
            _keepInFront = new Timer { Interval = 700 };
            _keepInFront.Tick += delegate
            {
                _accessibility.Watch();
                if (Native.GetForegroundWindow() != Handle)
                {
                    Native.SetForegroundWindow(Handle);
                    Activate();
                }
            };
        }

        // ---------- Pages ----------

        private void SetDrawMode(bool draw)
        {
            _drawMode = draw;
            _canvas.Visible = draw;
            _writePage.Visible = !draw;
            _bar.ToolsVisible = draw;
            _typing.Enabled = !draw;
            if (draw) _canvas.Focus(); else _text.Focus();
        }

        private void ApplyTools()
        {
            _canvas.BrushColor = _bar.SelectedColor;
            _canvas.BrushSize = _bar.BrushSize;
            _canvas.Eraser = _bar.EraserOn;
        }

        // ---------- Menu ----------

        private void OpenMenu(Point screenPoint)
        {
            _menu.ClearItems();
            if (_drawMode) _menu.Add("Write", Theme.Accent(4), delegate { SetDrawMode(false); });
            else _menu.Add("Draw", Theme.Accent(4), delegate { SetDrawMode(true); });
            _menu.Add("Clear", Theme.Accent(0), ClearPage);
            _menu.Add("Save picture", Theme.Accent(5), SavePicture);
            _menu.Open(PointToClient(screenPoint));
        }

        private void ClearPage()
        {
            if (_drawMode) _canvas.ClearSheet();
            else _text.Clear();
        }

        private void SavePicture()
        {
            Bitmap picture;
            if (_drawMode)
            {
                picture = _canvas.Snapshot();
            }
            else
            {
                Update(); // make sure the closed menu is gone from the screen
                picture = PictureSaver.CaptureScreen(_writePage.RectangleToScreen(_writePage.ClientRectangle));
            }
            using (picture)
            {
                string path = PictureSaver.Save(picture);
                if (path != null) ShowStatus("Saved to Pictures", "Saved");
                else ShowStatus("Couldn't save the picture", "Not saved");
            }
        }

        private void ShowStatus(string text, string shortText = null)
        {
            _bar.SetStatus(text, shortText);
            _clearStatus.Stop();
            _clearStatus.Start();
        }

        /// <summary>
        /// Sees every mouse click in the app before the controls do:
        /// right click opens the menu; a click outside an open menu only closes it.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, WM_LBUTTONDBLCLK = 0x0203;
            const int WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205, WM_RBUTTONDBLCLK = 0x0206;
            const int WM_MBUTTONDOWN = 0x0207;

            int msg = m.Msg;
            if (msg < WM_LBUTTONDOWN || msg > WM_MBUTTONDOWN) return false;

            Point screen = Control.MousePosition;
            bool onMenu = _menu.IsOpen && _menu.RectangleToScreen(_menu.ClientRectangle).Contains(screen);
            if (onMenu) return false; // the menu handles its own clicks

            if (msg == WM_RBUTTONDOWN || msg == WM_RBUTTONDBLCLK)
            {
                if (_menu.IsOpen) _menu.Close();
                return true; // nothing else reacts to the right button
            }
            if (msg == WM_RBUTTONUP)
            {
                OpenMenu(screen);
                return true;
            }
            if (_menu.IsOpen && (msg == WM_LBUTTONDOWN || msg == WM_LBUTTONDBLCLK || msg == WM_MBUTTONDOWN))
            {
                _menu.Close();
                _swallowLeftUp = msg != WM_MBUTTONDOWN;
                return true; // this click only closes the menu
            }
            if (msg == WM_LBUTTONUP && _swallowLeftUp)
            {
                _swallowLeftUp = false;
                return true;
            }
            return false;
        }

        // ---------- Window life ----------

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Application.AddMessageFilter(this);
            _accessibility.Start();
            _hook.Install();
            _keepInFront.Start();
            Activate();
            _text.Focus();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            _router.ResetHeldKeys();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            _keepInFront.Stop();
            _hook.Dispose();
            _accessibility.Dispose();
            base.OnFormClosed(e);
        }
    }
}
