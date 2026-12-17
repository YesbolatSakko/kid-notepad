using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Types into the text box like a normal notepad, but only for:
    /// letters A-Z, digits (top row and number pad), Space, Enter and Backspace.
    /// Shift (or Caps Lock already on) makes capital letters.
    /// Nothing happens while Ctrl, Alt or a Windows key is held.
    /// </summary>
    internal sealed class TypingReactor : IKeyReactor
    {
        private const int MaxLength = 20000; // so endless key holding can't slow things down

        private readonly TextBox _box;

        public TypingReactor(TextBox box)
        {
            _box = box;
        }

        public void OnKeyDown(KeyPress press)
        {
            if (press.CommandModifier) return;

            Keys k = press.Key;

            if (k == Keys.Back)
            {
                Backspace();
                return;
            }

            string text = null;
            if (k >= Keys.A && k <= Keys.Z)
            {
                bool upper = press.Shift ^ Control.IsKeyLocked(Keys.CapsLock);
                char c = (char)('a' + (k - Keys.A));
                text = (upper ? char.ToUpperInvariant(c) : c).ToString();
            }
            else if (k >= Keys.D0 && k <= Keys.D9)
                text = ((char)('0' + (k - Keys.D0))).ToString();
            else if (k >= Keys.NumPad0 && k <= Keys.NumPad9)
                text = ((char)('0' + (k - Keys.NumPad0))).ToString();
            else if (k == Keys.Space)
                text = " ";
            else if (k == Keys.Enter)
                text = "\r\n";

            if (text != null) Insert(text);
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
