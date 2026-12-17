using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// A key press after the router has cleaned it up: which key, whether it is
    /// an auto-repeat (key held down), and which modifiers were held.
    /// </summary>
    internal sealed class KeyPress
    {
        public Keys Key { get; private set; }
        public int ScanCode { get; private set; }
        public bool IsRepeat { get; private set; }
        public bool Shift { get; private set; }
        /// <summary>True if Ctrl, Alt or a Windows key is held (a "shortcut").</summary>
        public bool CommandModifier { get; private set; }
        /// <summary>True if Ctrl, and only Ctrl (no Alt or Windows key), is held.</summary>
        public bool CtrlOnly { get; private set; }

        public KeyPress(Keys key, int scanCode, bool isRepeat, bool shift, bool commandModifier, bool ctrlOnly)
        {
            CtrlOnly = ctrlOnly;
            Key = key;
            ScanCode = scanCode;
            IsRepeat = isRepeat;
            Shift = shift;
            CommandModifier = commandModifier;
        }
    }

    /// <summary>
    /// Something that reacts to keys. The text typing is one reactor; a future
    /// synthesizer (sound per key) would simply be another one added to the router.
    /// Called on the UI thread; keep each call fast.
    /// </summary>
    internal interface IKeyReactor
    {
        void OnKeyDown(KeyPress press);
        void OnKeyUp(KeyPress press);
    }
}
