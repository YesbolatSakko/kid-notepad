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

                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
