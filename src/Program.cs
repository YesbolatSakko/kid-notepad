using System;
using System.Threading;
using System.Windows.Forms;

namespace KidNotepad
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool isNew;
            using (new Mutex(true, "KidNotepad_SingleInstance", out isNew))
            {
                if (!isNew) return; // already running

                Theme.Scale = Native.SetupDpi();
                // An unexpected error must not pop up a dialog a child could click: keep going.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate { };

                Theme.LoadFonts();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
