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
        private static readonly Color Hint = Color.FromArgb(150, 160, 170);

        private readonly TextBox _text;
        private readonly Label _languageLabel;
        private readonly ContextMenuStrip _menu;
        private readonly KeyboardLanguages _languages = new KeyboardLanguages();
        private readonly KeyboardHook _hook = new KeyboardHook();
        private readonly AccessibilityGuard _accessibility = new AccessibilityGuard();
        private readonly KeyRouter _router;
        private readonly Timer _keepInFront;
        private readonly Timer _hideLanguageLabel;

        public MainForm()
        {
            Text = "Kid Notepad";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Paper;
            Padding = new Padding(60, 50, 60, 50);
            KeyPreview = false;

            _menu = new ContextMenuStrip();
            _menu.Font = new Font("Segoe UI", 20f);
            _menu.Opening += delegate { BuildMenu(); };
            BuildMenu();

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
                ContextMenuStrip = _menu,   // replaces the default copy/paste menu
                HideSelection = false,
            };

            // Small, quiet language name in the bottom-right corner, shown briefly on switch.
            // It has its own thin strip at the bottom, so the text never covers it.
            _languageLabel = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Bottom,

                TextAlign = ContentAlignment.BottomRight,
                Font = new Font("Segoe UI", 18f),
                ForeColor = Hint,
                BackColor = Paper,
                Text = "",
            };
            _languageLabel.Height = _languageLabel.Font.Height + 12; // fits the text at any display scaling
            Controls.Add(_languageLabel);
            Controls.Add(_text);
            _text.BringToFront(); // the text box fills whatever space the strip leaves

            _hideLanguageLabel = new Timer { Interval = 2500 };
            _hideLanguageLabel.Tick += delegate { _hideLanguageLabel.Stop(); _languageLabel.Text = ""; };
            _languages.Changed += ShowLanguage;

            var exit = new TripleEscapeExit(Close);
            _router = new KeyRouter(exit);
            _router.AddReactor(new LanguageSwitchReactor(_languages));
            _router.AddReactor(new TypingReactor(_text, _languages));
            // Later: _router.AddReactor(new SynthReactor(...));

            _hook.KeyEvent += _router.Handle;

            // If something (a touchpad gesture, a notification) takes the focus, take it back.
            _keepInFront = new Timer { Interval = 700 };
            _keepInFront.Tick += delegate
            {
                _accessibility.Watch();
                if (Native.GetForegroundWindow() != Handle && !_menu.Visible)
                {
                    Native.SetForegroundWindow(Handle);
                    Activate();
                }
            };
        }

        /// <summary>Right-click menu: Clear, then one entry per keyboard language.</summary>
        private void BuildMenu()
        {
            _menu.Items.Clear();
            _menu.Items.Add("Clear", null, delegate { _text.Clear(); });

            if (_languages.All.Count > 1)
            {
                _menu.Items.Add(new ToolStripSeparator());
                for (int i = 0; i < _languages.All.Count; i++)
                {
                    int index = i;
                    var item = new ToolStripMenuItem(_languages.NameOf(_languages.All[i]));
                    item.Checked = i == _languages.CurrentIndex;
                    item.Click += delegate { _languages.Select(index); };
                    _menu.Items.Add(item);
                }
            }
        }

        private void ShowLanguage()
        {
            _languageLabel.Text = _languages.NameOf(_languages.Current);
            _hideLanguageLabel.Stop();
            _hideLanguageLabel.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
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
            _keepInFront.Stop();
            _hook.Dispose();
            _accessibility.Dispose();
            base.OnFormClosed(e);
        }
    }
}
