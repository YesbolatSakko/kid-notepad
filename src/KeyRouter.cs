using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Turns raw hook events into clean KeyPress objects and passes them to every
    /// registered reactor. Also tracks held keys (for modifiers and auto-repeat)
    /// and watches for the exit gesture (Escape pressed three times).
    /// </summary>
    internal sealed class KeyRouter
    {
        // If we never saw a key's "up" (for example it was released while the
        // Ctrl+Alt+Del screen was open), forget it after this long.
        private const long StaleKeyMs = 10000;

        private readonly List<IKeyReactor> _reactors = new List<IKeyReactor>();
        private readonly Dictionary<int, long> _held = new Dictionary<int, long>(); // vk -> last seen down (ms)
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly TripleEscapeExit _exit;

        public KeyRouter(TripleEscapeExit exit)
        {
            _exit = exit;
        }

        public void AddReactor(IKeyReactor reactor)
        {
            _reactors.Add(reactor);
        }

        /// <summary>Forget all held keys (e.g. after the window was re-activated).</summary>
        public void ResetHeldKeys()
        {
            _held.Clear();
        }

        public void Handle(RawKey raw)
        {
            long now = _clock.ElapsedMilliseconds;
            DropStaleKeys(now);

            Keys key = (Keys)raw.VirtualKey;
            bool wasHeld = _held.ContainsKey(raw.VirtualKey);

            if (raw.IsDown) _held[raw.VirtualKey] = now;
            else _held.Remove(raw.VirtualKey);

            bool shift = IsHeld(Keys.LShiftKey) || IsHeld(Keys.RShiftKey) || IsHeld(Keys.ShiftKey);
            bool ctrl = IsHeld(Keys.LControlKey) || IsHeld(Keys.RControlKey) || IsHeld(Keys.ControlKey);
            bool altOrWin = IsHeld(Keys.LMenu) || IsHeld(Keys.RMenu) || IsHeld(Keys.Menu)
                         || IsHeld(Keys.LWin) || IsHeld(Keys.RWin);
            bool command = ctrl || altOrWin;

            var press = new KeyPress(key, raw.ScanCode, raw.IsDown && wasHeld, shift, command, ctrl && !altOrWin);

            if (raw.IsDown)
            {
                // Ctrl+Alt+Del opens a separate Windows screen; we never see the key-ups.
                if (key == Keys.Delete && command) _held.Clear();

                if (!press.IsRepeat && _exit.OnKeyDown(key)) return; // exiting

                foreach (var r in _reactors) r.OnKeyDown(press);
            }
            else
            {
                foreach (var r in _reactors) r.OnKeyUp(press);
            }
        }

        private bool IsHeld(Keys k)
        {
            return _held.ContainsKey((int)k);
        }

        private void DropStaleKeys(long now)
        {
            if (_held.Count == 0) return;
            List<int> stale = null;
            foreach (var pair in _held)
            {
                if (now - pair.Value > StaleKeyMs)
                {
                    if (stale == null) stale = new List<int>();
                    stale.Add(pair.Key);
                }
            }
            if (stale != null) foreach (int vk in stale) _held.Remove(vk);
        }
    }
}
