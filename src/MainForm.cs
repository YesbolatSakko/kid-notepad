using System;
using System.Drawing;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// The full-screen, always-on-top window with one big text area.
    /// </summary>
    internal sealed class MainForm : Form
    {
        // Calm colors: warm paper background, soft dark-blue text.
        private static readonly Color Paper = Color.FromArgb(246, 241, 231);
        private static readonly Color Ink = Color.FromArgb(52, 70, 92);

        private readonly TextBox _text;
        private readonly KeyboardHook _hook = new KeyboardHook();
        private readonly KeyRouter _router;
        private readonly Timer _keepInFront;

        public MainForm()
        {
            Text = "Kid Notepad";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Paper;
            Padding = new Padding(60, 50, 60, 50);
            KeyPreview = false;

            var menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.Font = new Font("Segoe UI", 20f);
            menu.Items.Add("Clear", null, delegate { _text.Clear(); });

            _text = new TextBox
            {
                Multiline = true,
                WordWrap = true,
                ScrollBars = ScrollBars.None,
                BorderStyle = BorderStyle.None,
                BackColor = Paper,
                ForeColor = Ink,
                Font = new Font("Segoe UI", 56f, FontStyle.Regular),
                Dock = DockStyle.Fill,
                AllowDrop = false,
                ShortcutsEnabled = false,   // no built-in copy/paste/undo shortcuts
                ContextMenuStrip = menu,    // replaces the default copy/paste menu
                HideSelection = false,
            };
            Controls.Add(_text);

            var exit = new TripleEscapeExit(Close);
            _router = new KeyRouter(exit);
            _router.AddReactor(new TypingReactor(_text));
            // Later: _router.AddReactor(new SynthReactor(...));

            _hook.KeyEvent += _router.Handle;

            // If something (a touchpad gesture, a notification) takes the focus, take it back.
            _keepInFront = new Timer { Interval = 700 };
            _keepInFront.Tick += delegate
            {
                if (Native.GetForegroundWindow() != Handle && !menu.Visible)
                {
                    Native.SetForegroundWindow(Handle);
                    Activate();
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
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
            _keepInFront.Stop();
            _hook.Dispose();
            base.OnFormClosed(e);
        }
    }
}
