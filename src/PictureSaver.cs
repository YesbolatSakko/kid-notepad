using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace KidNotepad
{
    /// <summary>Saves pictures to "Pictures\Kid Notepad", named by date and time.</summary>
    internal static class PictureSaver
    {
        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Kid Notepad"); }
        }

        /// <summary>Returns the saved file path, or null if saving failed.</summary>
        public static string Save(Bitmap picture)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, "Kid Notepad " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
                picture.Save(path, ImageFormat.Png);
                return path;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>A copy of what is on the screen inside the given screen rectangle.</summary>
        public static Bitmap CaptureScreen(Rectangle screenRect)
        {
            var bmp = new Bitmap(Math.Max(1, screenRect.Width), Math.Max(1, screenRect.Height));
            using (var g = Graphics.FromImage(bmp))
                g.CopyFromScreen(screenRect.Location, Point.Empty, screenRect.Size);
            return bmp;
        }
    }
}
