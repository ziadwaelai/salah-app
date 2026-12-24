using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Salah
{
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
        /// Windows 11 paints the title bar in these colors; older versions ignore it.
        public static void TitleBar(Form f, Color back, Color text)
        {
            int b = ColorTranslator.ToWin32(back), t = ColorTranslator.ToWin32(text);
            DwmSetWindowAttribute(f.Handle, 35, ref b, 4);
            DwmSetWindowAttribute(f.Handle, 36, ref t, 4);
        }
        /// Back to the top of the always-on-top windows, without taking focus.
        public static void Pin(Form f) { SetWindowPos(f.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
    }

    static class Ui
    {
        public static readonly Color Ink = Color.FromArgb(29, 37, 80);
        static readonly Color[] Sky = { Color.FromArgb(68, 87, 184), Color.FromArgb(21, 121, 189), Color.FromArgb(255, 193, 69), Color.FromArgb(217, 67, 47), Ink };
        public static Color Back(Prayer p) { return Sky[(int)p]; }
        public static Color Fore(Prayer p) { return p == Prayer.Asr ? Ink : Color.White; }

        /// The last minutes look the same for every prayer.
        public static readonly Color Urgent = Color.FromArgb(184, 28, 36);
        static readonly Color[] Discs = { Color.FromArgb(255, 200, 69), Color.FromArgb(255, 224, 130), Color.FromArgb(232, 88, 38), Color.FromArgb(255, 193, 69), Color.FromArgb(226, 230, 245) };
        /// The sun, or the moon at Isha.
        public static Color Disc(Prayer p) { return Discs[(int)p]; }
        public static Color Ground(Prayer p) { return p == Prayer.Isha ? Mix(Ink, Color.White, 0.1) : Mix(Back(p), p == Prayer.Asr ? Discs[2] : Ink, p == Prayer.Asr ? 0.35 : 0.28); }
        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static float scale;
        public static int S(double v)
        {
            if (scale == 0) using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            return (int)Math.Round(v * scale);
        }

        static readonly string Family = HasDubai() ? "Dubai" : "Segoe UI";
        static bool HasDubai() { using (var f = new Font("Dubai", 10)) return f.Name == "Dubai"; }
        public static Font Font(float px, bool bold) { return new Font(Family, Math.Max(1, px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }

        public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags align)
        {
            TextRenderer.DrawText(g, s, f, r, c, align | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        /// Smooth-edged text for very large sizes, flush with the right side of `r`.
        public static void BigText(Graphics g, string s, Font f, Rectangle r, Color c)
        {
            using (var path = new GraphicsPath(FillMode.Winding))
            using (var format = new StringFormat(StringFormatFlags.DirectionRightToLeft | StringFormatFlags.NoWrap))
            using (var move = new Matrix())
            using (var brush = new SolidBrush(c))
            {
                path.AddString(s, f.FontFamily, (int)f.Style, f.Size, PointF.Empty, format);
                RectangleF b = path.GetBounds();
                move.Translate(r.Right - b.Right, r.Top + (r.Height - b.Height) / 2 - b.Top);
                path.Transform(move);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(brush, path);
            }
        }

        public static GraphicsPath Rounded(RectangleF r, float d)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Words
        public static string Digits(string s)
        {
            char[] c = s.ToCharArray();
            for (int i = 0; i < c.Length; i++) if (c[i] >= '0' && c[i] <= '9') c[i] = (char)(c[i] - '0' + '٠');
            return new string(c);
        }
        public static string Clock(DateTime utc)
        {
            DateTime t = Schedule.ToCairo(utc);
            return Digits(((t.Hour + 11) % 12 + 1) + ":" + t.Minute.ToString("00")) + (t.Hour < 12 ? " ص" : " م");
        }
        static string Unit(int n, string one, string dual, string plural)
        {
            return n == 1 ? one : n == 2 ? dual : Digits(n.ToString()) + " " + (n <= 10 ? plural : one);
        }
        public static string Minutes(int n) { return Unit(n, "دقيقة", "دقيقتين", "دقايق"); }
        public static string Duration(TimeSpan t)
        {
            int m = Math.Max(1, (int)Math.Ceiling(t.TotalMinutes)), h = m / 60;
            string hours = h > 0 ? Unit(h, "ساعة", "ساعتين", "ساعات") : "", mins = m % 60 > 0 ? Minutes(m % 60) : "";
            return hours + (hours != "" && mins != "" ? " و" : "") + mins;
        }
        public static string Countdown(TimeSpan t)
        {
            int s = Math.Max(0, (int)Math.Ceiling(t.TotalSeconds));
            return Digits((s / 60) + ":" + (s % 60).ToString("00"));
        }
    }

    public static class IconArt
    {
        /// A gold crescent on a night-blue disc.
        public static Bitmap Draw(int size)
        {
            var bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var moon = new GraphicsPath())
            using (var bite = new GraphicsPath())
            using (var night = new SolidBrush(Ui.Ink))
            using (var gold = new SolidBrush(Color.FromArgb(255, 200, 69)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float r = size / 2f;
                g.FillEllipse(night, 0, 0, size - 0.5f, size - 0.5f);
                g.FillEllipse(gold, r * 0.36f, r * 0.36f, r * 1.28f, r * 1.28f);
                g.FillEllipse(night, r * 0.74f, r * 0.34f, r * 1.06f, r * 1.06f);
            }
            return bmp;
        }
        public static Icon Make(int size)
        {
            using (Bitmap bmp = Draw(size))
            {
                IntPtr h = bmp.GetHicon();
                try { using (Icon i = Icon.FromHandle(h)) return (Icon)i.Clone(); } finally { Native.DestroyIcon(h); }
            }
        }
    }

    /// A round check mark that still behaves as a real check box (keyboard, screen readers).
    class Tick : CheckBox
    {
        public Color Mark; // the check itself
        public Tick() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoCheck = false; Cursor = Cursors.Hand; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = Width, line = w / 18f;
            var circle = new RectangleF(line + 2, line + 2, w - 2 * line - 5, w - 2 * line - 5);
            using (var pen = new Pen(ForeColor, line)) g.DrawEllipse(pen, circle);
            if (Checked)
                using (var fill = new SolidBrush(ForeColor))
                using (var pen = new Pen(Mark, w / 11f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.FillEllipse(fill, circle);
                    g.DrawLines(pen, new[] { new PointF(w * .31f, w * .52f), new PointF(w * .44f, w * .65f), new PointF(w * .69f, w * .37f) });
                }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle, ForeColor, BackColor);
        }
    }

    class FlatBtn : Button
    {
        public bool Filled;
        public FlatBtn() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float line = Math.Max(2, Height / 32f);
            using (GraphicsPath p = Ui.Rounded(new RectangleF(line, line, Width - 2 * line - 1, Height - 2 * line - 1), Height * 0.42f))
            {
                if (Filled) using (var b = new SolidBrush(ForeColor)) g.FillPath(b, p);
                else using (var pen = new Pen(ForeColor, line)) g.DrawPath(pen, p);
            }
            Ui.Text(g, Text, Font, ClientRectangle, Filled ? BackColor : ForeColor, TextFormatFlags.HorizontalCenter);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -Height / 8, -Height / 8), Filled ? BackColor : ForeColor, Filled ? ForeColor : BackColor);
        }
    }
}
