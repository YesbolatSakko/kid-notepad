using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace KidNotepad
{
    /// <summary>
    /// The app's look in one place: colors, fonts, sizes.
    /// Warm paper, dark brown ink, soft pastel accents.
    /// </summary>
    internal static class Theme
    {
        // Paper and ink. Ink on paper has a contrast of about 10:1 (very easy to read).
        public static readonly Color Paper = Color.FromArgb(246, 241, 231);
        public static readonly Color Ink = Color.FromArgb(74, 58, 46);
        public static readonly Color InkSoft = Color.FromArgb(150, 132, 116);   // quiet labels
        public static readonly Color Surface = Color.FromArgb(252, 249, 243);   // menu / toolbar
        public static readonly Color SurfaceHover = Color.FromArgb(241, 232, 218);
        public static readonly Color Line = Color.FromArgb(230, 220, 205);
        public static readonly Color Shadow = Color.FromArgb(92, 70, 50);

        /// <summary>Pastel brush colors: soft versions of the main colors, plus brown.</summary>
        public static readonly Color[] Palette =
        {
            Color.FromArgb(108, 86, 70),   // cocoa brown
            Color.FromArgb(229, 150, 150), // rose (red)
            Color.FromArgb(240, 180, 130), // peach (orange)
            Color.FromArgb(240, 212, 128), // butter (yellow)
            Color.FromArgb(160, 201, 150), // sage (green)
            Color.FromArgb(146, 192, 224), // sky (blue)
            Color.FromArgb(184, 164, 220), // lavender (purple)
            Color.FromArgb(240, 176, 202), // blossom (pink)
        };

        /// <summary>Pastel accents for the little dots in the menu.</summary>
        public static Color Accent(int i) { return Palette[1 + (i % (Palette.Length - 1))]; }

        /// <summary>Screen scale (1.0 at 100%, 1.5 at 150% ...). Set once at startup.</summary>
        public static float Scale = 1f;
        public static int S(float px) { return (int)Math.Round(px * Scale); }

        // ---- Fonts: Nunito (SIL OFL), embedded in the exe ----
        private static readonly PrivateFontCollection Fonts = new PrivateFontCollection();
        private static FontFamily _text, _ui;

        // Sizes are given in points at 100% scale and converted to real pixels here, so they
        // follow the screen's actual scale (Windows may report an outdated one otherwise).
        public static Font TextFont(float points) { return new Font(_text ?? Fallback(), Px(points), FontStyle.Regular, GraphicsUnit.Pixel); }
        public static Font UiFont(float points) { return new Font(_ui ?? Fallback(), Px(points), FontStyle.Regular, GraphicsUnit.Pixel); }
        private static float Px(float points) { return points * 96f / 72f * Scale; }

        public static void LoadFonts()
        {
            _text = Load("NunitoKidText.ttf", "Nunito Kid Text");
            _ui = Load("NunitoKidUI.ttf", "Nunito Kid UI");
        }

        private static FontFamily Fallback()
        {
            foreach (var name in new[] { "Segoe UI Variable Display", "Segoe UI" })
            {
                try { return new FontFamily(name); } catch (ArgumentException) { }
            }
            return FontFamily.GenericSansSerif;
        }

        private static FontFamily Load(string resource, string family)
        {
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("KidNotepad." + resource);
                if (s == null) return null;
                byte[] data;
                using (s) { data = new byte[s.Length]; s.Read(data, 0, data.Length); }

                // GDI+ copy (for drawing) — the memory must stay alive, so it is never freed.
                IntPtr mem = Marshal.AllocCoTaskMem(data.Length);
                Marshal.Copy(data, 0, mem, data.Length);
                Fonts.AddMemoryFont(mem, data.Length);

                // GDI copy (for the text box and TextRenderer).
                uint count = 0;
                Native.AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, ref count);

                foreach (var f in Fonts.Families)
                    if (f.Name == family) return f;
                return null;
            }
            catch
            {
                return null;
            }
        }

        // ---- Shapes ----
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Soft blurred-looking shadow under a rounded shape.</summary>
        public static void DrawSoftShadow(Graphics g, RectangleF r, float radius, int spread)
        {
            for (int i = spread; i >= 1; i--)
            {
                int alpha = (int)(18.0 * (spread - i + 1) / spread);
                var rr = new RectangleF(r.X - i, r.Y - i + spread / 3f, r.Width + 2 * i, r.Height + 2 * i);
                using (var path = RoundRect(rr, radius + i))
                using (var b = new SolidBrush(Color.FromArgb(alpha, Shadow)))
                    g.FillPath(b, path);
            }
        }
    }
}
