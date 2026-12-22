using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Salah
{
    /// Top: the current prayer over the sun's real path today, right to left, with the five prayers on it.
    /// Bottom: the day's list, or the settings.
    class MainForm : Form
    {
        static readonly int W = Ui.S(384), Pad = Ui.S(24), HeroH = Ui.S(292), Horizon = Ui.S(226), RowH = Ui.S(48), ListTop = HeroH + Ui.S(10), FootTop = ListTop + 5 * RowH + Ui.S(4);
        readonly App app;
        readonly Tick[] ticks = new Tick[5];
        readonly FlatBtn prayed = new FlatBtn { Size = new Size(Ui.S(96), Ui.S(42)) };
        readonly LinkLabel swap = new LinkLabel();
        readonly Panel settings = new Panel { Visible = false, BackColor = Color.White };
        readonly Font nameFont = Ui.Font(Ui.S(52), true), textFont = Ui.Font(Ui.S(17), false), boldFont = Ui.Font(Ui.S(17), true), smallFont = Ui.Font(Ui.S(15), false), comboFont = Ui.Font(Ui.S(14), false);
        Window[] day;
        int open;
        DateTime now;
        PointF[] path;
        string pathKey;

        public MainForm(App a)
        {
            app = a;
            Text = "مواقيت الصلاة";
            Icon = IconArt.Make(32);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            ForeColor = Ui.Ink;
            Font = smallFont;
            DoubleBuffered = true;
            ClientSize = new Size(W, FootTop + Ui.S(48));

            prayed.Font = Ui.Font(Ui.S(16), true);
            prayed.Location = new Point(Pad, Ui.S(26));
            prayed.Click += delegate { app.TogglePrayed(day[open]); };
            Controls.Add(prayed);
            for (int i = 0; i < 5; i++)
            {
                int n = i, size = Ui.S(30);
                ticks[i] = new Tick { Size = new Size(size, size), Location = new Point(Pad, ListTop + i * RowH + (RowH - size) / 2) };
                ticks[i].Click += delegate { app.TogglePrayed(day[n]); };
                Controls.Add(ticks[i]);
            }

            settings.Bounds = new Rectangle(0, ListTop, W, FootTop - ListTop);
            Controls.Add(settings);
            ComboBox city = Combo(0, "المدينة", 156), lead = Combo(1, "التنبيه الكبير قبل آخر الوقت بـ", 112);
            foreach (City c in City.All) city.Items.Add(c);
            city.SelectedItem = app.City;
            city.SelectedIndexChanged += delegate { app.City = (City)city.SelectedItem; app.SaveSettings(); };
            foreach (int m in App.Leads) lead.Items.Add(Ui.Minutes(m));
            lead.SelectedIndex = Array.IndexOf(App.Leads, app.Lead);
            lead.SelectedIndexChanged += delegate { app.Lead = App.Leads[lead.SelectedIndex]; app.SaveSettings(); };
            CheckBox adhan = Check(2, "فكّرني أول ما الأذان يأذن", app.AtAdhan), auto = Check(3, "شغّله مع ويندوز", App.AutoStart);
            adhan.CheckedChanged += delegate { app.AtAdhan = adhan.Checked; app.SaveSettings(); };
            auto.CheckedChanged += delegate { App.AutoStart = auto.Checked; };

            swap.Font = smallFont;
            swap.AutoSize = true;
            swap.LinkBehavior = LinkBehavior.HoverUnderline;
            swap.LinkColor = swap.ActiveLinkColor = Color.FromArgb(84, 92, 128);
            swap.RightToLeft = RightToLeft.Yes;
            swap.LinkClicked += delegate { ShowSettings(!settings.Visible); };
            Controls.Add(swap);
            ShowSettings(false);
        }

        public void ShowSettings(bool on)
        {
            settings.Visible = on;
            for (int i = 0; i < 5; i++) ticks[i].Visible = TickShown(i);
            swap.Text = on ? "ارجع للمواقيت" : "الإعدادات";
            swap.Location = new Point(W - Pad - swap.Width, FootTop + Ui.S(8));
        }

        bool TickShown(int i) { return !settings.Visible && day != null && now >= day[i].Start; }

        Rectangle Row(int i) { return new Rectangle(Pad, i * RowH, W - 2 * Pad, RowH); }
        ComboBox Combo(int row, string label, int width)
        {
            Rectangle r = Row(row);
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.System, Font = comboFont, RightToLeft = RightToLeft.Yes, Width = Ui.S(width), Left = r.Left, AccessibleName = label, MaxDropDownItems = 12 };
            settings.Controls.Add(box);
            box.Top = r.Top + (r.Height - box.Height) / 2;
            settings.Controls.Add(new Label { Text = label, RightToLeft = RightToLeft.Yes, TextAlign = ContentAlignment.MiddleLeft, Bounds = Rectangle.FromLTRB(box.Right, r.Top, r.Right, r.Bottom) });
            return box;
        }
        CheckBox Check(int row, string label, bool on)
        {
            var c = new CheckBox { Text = label, Checked = on, RightToLeft = RightToLeft.Yes, TextAlign = ContentAlignment.MiddleLeft, CheckAlign = ContentAlignment.MiddleLeft, Bounds = Row(row), Cursor = Cursors.Hand };
            settings.Controls.Add(c);
            return c;
        }

        public void Show(DateTime utc, Window[] list)
        {
            now = utc; day = list;
            // Between sunrise and Dhuhr no prayer is on, so the next one is shown.
            open = Array.FindIndex(day, w => now < w.End);
            Color sky = Ui.Back(day[open].Id), fore = Ui.Fore(day[open].Id);
            bool done = app.Prayed(day[open]);
            prayed.BackColor = sky; prayed.ForeColor = fore;
            prayed.Filled = !done;
            prayed.Text = done ? "صليتها" : "صليت";
            prayed.Visible = now >= day[open].Start;
            prayed.Invalidate();
            for (int i = 0; i < 5; i++)
            {
                ticks[i].BackColor = i == open ? Tint(day[i].Id) : Color.White;
                ticks[i].ForeColor = day[i].Id == Prayer.Asr ? Ui.Ground(Prayer.Asr) : Ui.Back(day[i].Id);
                ticks[i].Mark = Ui.Fore(day[i].Id);
                ticks[i].Visible = TickShown(i);
                ticks[i].Checked = app.Prayed(day[i]);
                ticks[i].AccessibleName = "صليت " + day[i].Name;
            }
            string key = day[0].Key + app.City.Id;
            if (key != pathKey) { pathKey = key; BuildPath(); }
            if (IsHandleCreated) Native.TitleBar(this, sky, fore);
            Invalidate();
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (day != null) Native.TitleBar(this, Ui.Back(day[open].Id), Ui.Fore(day[open].Id));
        }

        static Color Tint(Prayer p) { return Ui.Mix(Color.White, Ui.Back(p), 0.13); }

        // The sun's path
        DateTime From { get { return day[0].Start.AddMinutes(-70); } }
        DateTime To { get { return day[4].Start.AddMinutes(110); } }
        double pxPerDegree;
        PointF At(DateTime t)
        {
            double x = (t - From).TotalMinutes / (To - From).TotalMinutes;
            return new PointF((float)(W - x * W), (float)(Horizon - Times.Altitude(t, app.City) * pxPerDegree));
        }
        void BuildPath()
        {
            double peak = Times.Altitude(day[1].Start, app.City);
            pxPerDegree = Ui.S(78) / Math.Max(peak, 40);
            var list = new List<PointF>();
            for (DateTime t = From; t <= To; t = t.AddMinutes(12)) list.Add(At(t));
            path = list.ToArray();
        }
        static void Dot(Graphics g, Brush b, PointF p, float r) { g.FillEllipse(b, p.X - r, p.Y - r, 2 * r, 2 * r); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (day == null) return;
            Graphics g = e.Graphics;
            Window cur = day[open];
            Color sky = Ui.Back(cur.Id), fore = Ui.Fore(cur.Id), ground = Ui.Ground(cur.Id);
            using (var b = new SolidBrush(sky)) g.FillRectangle(b, 0, 0, W, HeroH);
            using (var b = new SolidBrush(ground)) g.FillRectangle(b, 0, Horizon, W, HeroH - Horizon);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(new Rectangle(0, 0, W, HeroH));
            using (var pen = new Pen(Color.FromArgb(120, fore), Ui.S(2))) g.DrawCurve(pen, path);
            using (var full = new SolidBrush(fore))
            using (var skyB = new SolidBrush(sky))
            using (var groundB = new SolidBrush(ground))
            using (var sun = new SolidBrush(Ui.Disc(cur.Id)))
            {
                // Late at night it rests at the edge of the picture.
                DateTime late = day[4].Start.AddMinutes(55);
                PointF s = At(now < late ? now : late);
                s.Y = Math.Min(s.Y, HeroH - Ui.S(20));
                Dot(g, s.Y > Horizon ? groundB : skyB, s, Ui.S(18));
                Dot(g, sun, s, Ui.S(14));
                foreach (Window w in day)
                {
                    PointF p = At(w.Start);
                    Dot(g, full, p, Ui.S(5));
                    if (!app.Prayed(w)) Dot(g, p.Y > Horizon ? groundB : skyB, p, Ui.S(3));
                }
            }
            g.ResetClip();
            g.SmoothingMode = SmoothingMode.Default;

            var right = TextFormatFlags.Right;
            Ui.Text(g, cur.Name, nameFont, new Rectangle(Pad, Ui.S(8), W - 2 * Pad, Ui.S(74)), fore, right);
            string line = now < cur.Start ? "فاضل " + Ui.Duration(cur.Start - now) + " على الأذان"
                : app.Prayed(cur) ? "تقبّل الله. الجاية " + cur.Next
                : "فاضل " + Ui.Duration(cur.End - now) + " على " + cur.Until;
            Ui.Text(g, line, textFont, new Rectangle(Pad, Ui.S(82), W - 2 * Pad, Ui.S(30)), fore, right);

            for (int i = 0; i < 5; i++)
            {
                var r = new Rectangle(0, ListTop + i * RowH, W, RowH);
                if (i == open) using (var b = new SolidBrush(Tint(day[i].Id))) g.FillRectangle(b, r);
                Font f = i == open ? boldFont : textFont;
                Ui.Text(g, day[i].Name, f, new Rectangle(Pad, r.Top, W - 2 * Pad, RowH), Ui.Ink, right);
                Ui.Text(g, Ui.Clock(day[i].Start), f, new Rectangle(Pad + Ui.S(48), r.Top, W / 2, RowH), Ui.Ink, TextFormatFlags.Left);
            }
        }

        protected override bool ProcessCmdKey(ref Message m, Keys k)
        {
            if (k == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref m, k);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { Icon.Dispose(); prayed.Font.Dispose(); nameFont.Dispose(); textFont.Dispose(); boldFont.Dispose(); smallFont.Dispose(); comboFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
