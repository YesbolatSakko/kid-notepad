using System;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Ctrl+Z undoes, Ctrl+Y (or Ctrl+Shift+Z) redoes. The keys are read by their
    /// place on the keyboard, so they work in any typing language.
    /// Holding them repeats, like in other programs.
    /// </summary>
    internal sealed class UndoReactor : IKeyReactor
    {
        private readonly Action _undo, _redo;

        public UndoReactor(Action undo, Action redo)
        {
            _undo = undo;
            _redo = redo;
        }

        public void OnKeyDown(KeyPress press)
        {
            if (!press.CtrlOnly) return;
            if (press.Key == Keys.Z && !press.Shift) _undo();
            else if (press.Key == Keys.Y || (press.Key == Keys.Z && press.Shift)) _redo();
        }

        public void OnKeyUp(KeyPress press) { }
    }
}
