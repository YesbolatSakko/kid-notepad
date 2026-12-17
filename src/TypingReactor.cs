using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Types into the text box like a normal notepad, but only for:
    /// letters (in the chosen keyboard language), digits (top row and number pad),
    /// Space, Enter and Backspace. Shift (or Caps Lock already on) makes capitals.
    /// Nothing happens while Ctrl, Alt or a Windows key is held.
    /// </summary>
    internal sealed class TypingReactor : IKeyReactor
    {
        private const int MaxLength = 20000; // so endless key holding can't slow things down

        private readonly TextBox _box;
        private readonly KeyboardLanguages _languages;

        public TypingReactor(TextBox box, KeyboardLanguages languages)
        {
            _box = box;
            _languages = languages;
        }

        /// <summary>Off while drawing, so hidden text doesn't fill up.</summary>
        public bool Enabled = true;

        public void OnKeyDown(KeyPress press)
        {
            if (!Enabled || press.CommandModifier) return;

            Keys k = press.Key;

            if (k == Keys.Back)
            {
                Backspace();
                return;
            }

            string text = null;
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9)
                text = ((char)('0' + (k - Keys.NumPad0))).ToString();
            else if (k == Keys.Space)
                text = " ";
            else if (k == Keys.Enter)
                text = "\r\n";
            else
                text = LetterOrDigit(press);

            if (text != null) Insert(text);
        }

        /// <summary>
        /// Asks Windows which character this key makes in the chosen keyboard language.
        /// Only letters (any alphabet) and digits are allowed; punctuation is ignored.
        /// </summary>
        private string LetterOrDigit(KeyPress press)
        {
            bool digitKey = press.Key >= Keys.D0 && press.Key <= Keys.D9;
            string digit = digitKey ? ((char)('0' + (press.Key - Keys.D0))).ToString() : null;

            var state = new byte[256];
            if (press.Shift) state[(int)Keys.ShiftKey] = 0x80;
            if (Control.IsKeyLocked(Keys.CapsLock)) state[(int)Keys.CapsLock] = 0x01;

            var buf = new char[8];
            // Flag 4 = don't disturb Windows' own keyboard state (dead keys etc.).
            int n = Native.ToUnicodeEx((uint)press.Key, (uint)press.ScanCode, state, buf, buf.Length, 4,
                _languages.Current.Handle);
            if (n == 1 && char.IsLetter(buf[0])) return buf[0].ToString();

            // Top-row keys: a letter if the layout puts one there (e.g. Kazakh ә, і, ң),
            // otherwise always the digit itself (never !, @, # ...).
            return digit;
        }

        public void OnKeyUp(KeyPress press)
        {
        }

        private void Insert(string text)
        {
            if (_box.TextLength + text.Length > MaxLength) return;
            _box.SelectedText = text; // inserts at the cursor (replaces a mouse selection)
            _box.ScrollToCaret();
        }

        private void Backspace()
        {
            if (_box.SelectionLength > 0)
            {
                _box.SelectedText = "";
                return;
            }
            int pos = _box.SelectionStart;
            if (pos == 0) return;

            // Remove "\r\n" as one unit.
            int remove = 1;
            if (pos >= 2 && _box.Text[pos - 1] == '\n' && _box.Text[pos - 2] == '\r') remove = 2;

            _box.Select(pos - remove, remove);
            _box.SelectedText = "";
            _box.ScrollToCaret();
        }
    }
}
