using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Exit gesture: Escape pressed three times in a row, all within WindowMs.
    /// Any other key in between starts the count over.
    /// </summary>
    internal sealed class TripleEscapeExit
    {
        public const int PressesNeeded = 3;
        public const long WindowMs = 1500;

        private readonly Action _onExit;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private int _count;
        private long _firstPressMs;

        public TripleEscapeExit(Action onExit)
        {
            _onExit = onExit;
        }

        /// <summary>Feed every (non-repeat) key down. Returns true if the app is exiting.</summary>
        public bool OnKeyDown(Keys key)
        {
            if (key != Keys.Escape)
            {
                _count = 0;
                return false;
            }

            long now = _clock.ElapsedMilliseconds;
            if (_count == 0 || now - _firstPressMs > WindowMs)
            {
                _count = 1;
                _firstPressMs = now;
                return false;
            }

            _count++;
            if (_count >= PressesNeeded)
            {
                _count = 0;
                _onExit();
                return true;
            }
            return false;
        }
    }
}
