using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// The keyboard languages installed in Windows, and which one the app types in.
    /// This only changes how keys are turned into letters inside this app;
    /// the Windows language setting itself is not touched.
    /// </summary>
    internal sealed class KeyboardLanguages
    {
        private readonly List<InputLanguage> _all = new List<InputLanguage>();
        private int _index;

        public event Action Changed;

        public KeyboardLanguages()
        {
            foreach (InputLanguage lang in InputLanguage.InstalledInputLanguages) _all.Add(lang);
            if (_all.Count == 0) _all.Add(InputLanguage.DefaultInputLanguage);

            IntPtr current = InputLanguage.CurrentInputLanguage.Handle;
            _index = Math.Max(0, _all.FindIndex(l => l.Handle == current));
        }

        public IList<InputLanguage> All { get { return _all.AsReadOnly(); } }
        public int CurrentIndex { get { return _index; } }
        public InputLanguage Current { get { return _all[_index]; } }

        public void Select(int index)
        {
            if (index < 0 || index >= _all.Count) return;
            _index = index;
            var handler = Changed;
            if (handler != null) handler();
        }

        public void Next()
        {
            Select((_index + 1) % _all.Count);
        }

        /// <summary>Short display name, e.g. "English", "Русский", "Қазақ тілі".</summary>
        public string NameOf(InputLanguage lang)
        {
            var culture = lang.Culture;
            if (!culture.IsNeutralCulture && culture.Parent != null && culture.Parent.Name.Length > 0)
                culture = culture.Parent;
            string name = culture.NativeName;
            name = char.ToUpper(name[0], culture) + name.Substring(1);

            // Two layouts for the same language (e.g. English US and UK): add the layout name.
            int sameLanguage = _all.FindAll(l => l.Culture.TwoLetterISOLanguageName == lang.Culture.TwoLetterISOLanguageName).Count;
            if (sameLanguage > 1) name += " (" + lang.LayoutName + ")";
            return name;
        }
    }

    /// <summary>
    /// Switches the typing language with the usual Windows shortcuts:
    /// Alt+Shift, Ctrl+Shift and Win+Space. (Windows itself never sees them.)
    /// </summary>
    internal sealed class LanguageSwitchReactor : IKeyReactor
    {
        private readonly KeyboardLanguages _languages;
        private bool _altHeld, _ctrlHeld, _shiftHeld, _winHeld;

        public LanguageSwitchReactor(KeyboardLanguages languages)
        {
            _languages = languages;
        }

        public void OnKeyDown(KeyPress press)
        {
            if (press.IsRepeat) return;
            Keys k = press.Key;
            bool isShift = k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.ShiftKey;
            bool isAlt = k == Keys.LMenu || k == Keys.RMenu || k == Keys.Menu;
            bool isCtrl = k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.ControlKey;
            bool isWin = k == Keys.LWin || k == Keys.RWin;

            if ((isShift && (_altHeld || _ctrlHeld)) || ((isAlt || isCtrl) && _shiftHeld) || (k == Keys.Space && _winHeld))
                _languages.Next();

            if (isShift) _shiftHeld = true;
            if (isAlt) _altHeld = true;
            if (isCtrl) _ctrlHeld = true;
            if (isWin) _winHeld = true;
        }

        public void OnKeyUp(KeyPress press)
        {
            Keys k = press.Key;
            if (k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.ShiftKey) _shiftHeld = false;
            if (k == Keys.LMenu || k == Keys.RMenu || k == Keys.Menu) _altHeld = false;
            if (k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.ControlKey) _ctrlHeld = false;
            if (k == Keys.LWin || k == Keys.RWin) _winHeld = false;
        }
    }
}
