using System;
using System.Drawing;
using System.Windows.Forms;

namespace Salah
{
    /// Last call: fills the screen, with a sun that sets as the time runs out (at Fajr it rises, as sunrise ends it).
    /// In the final minutes it turns red and the countdown becomes the big text.
    /// At adhan: a card in the corner. Either way it stays until a button is clicked.
    class AlertForm : Form
    {
        readonly Due due;
        readonly Font nameFont, lineFont;
        readonly Rectangle nameBox, lineBox;
        public readonly FlatBtn Yes, No;
        public string Line, Big;
        public bool Urgent;
        bool answered;
        readonly int lead, horizon, radius, discX;
        int discY = int.MinValue;

        public AlertForm(Due d, Screen screen, int leadMinutes, Action<bool> onAnswer)
        {
            due = d; lead = leadMinutes; Big = d.Window.Name;
            bool big = d.LastCall;
            Rectangle area = screen.WorkingArea;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            Text = "تنبيه الصلاة";
            BackColor = Ui.Back(d.Window.Id);
            ForeColor = Ui.Fore(d.Window.Id);
            Bounds = big ? screen.Bounds : new Rectangle(area.Right - Ui.S(404), area.Bottom - Ui.S(234), Ui.S(380), Ui.S(210));

            int w = ClientSize.Width, h = ClientSize.Height, pad = big ? w * 9 / 100 : Ui.S(24);
            float name = big ? Math.Min(h * 0.30f, w * 0.2f) : Ui.S(44), line = big ? Math.Min(h * 0.055f, w * 0.036f) : Ui.S(16);
            nameFont = Ui.Font(name, true);
            lineFont = Ui.Font(line, false);
            int nameH = (int)(name * 1.45), lineH = (int)(line * 1.9), btnH = big ? Math.Max(Ui.S(60), h * 7 / 100) : Ui.S(42), gap = big ? h * 5 / 100 : Ui.S(10);
            horizon = big ? h * 82 / 100 : h;
            radius = (int)Math.Min(h * 0.27, w * 0.15);
            discX = w * 21 / 100;
            int top = (horizon - nameH - lineH - gap - btnH) / 2;
            nameBox = new Rectangle(pad, top, w - 2 * pad, nameH);
            lineBox = new Rectangle(pad, nameBox.Bottom, w - 2 * pad, lineH);

            Font btnFont = Ui.Font(btnH * 0.4f, true);
            Yes = Btn(big ? "صليت" : "هقوم أصلي", true, btnFont, btnH);
            No = Btn("فكّرني بعدين", false, btnFont, btnH);
            Yes.Location = new Point(w - pad - Yes.Width, lineBox.Bottom + gap);
            PlaceNo();
            Yes.Click += delegate { answered = true; onAnswer(true); };
            No.Click += delegate { answered = true; onAnswer(false); };
            Controls.Add(Yes); Controls.Add(No);
        }

        FlatBtn Btn(string text, bool filled, Font f, int h)
        {
            return new FlatBtn { Text = text, Filled = filled, Font = f, BackColor = BackColor, ForeColor = ForeColor, Size = new Size(TextRenderer.MeasureText(text, f).Width + h, h) };
        }

        void PlaceNo() { No.Location = new Point(Yes.Left - Yes.Height / 3 - No.Width, Yes.Top); }

        public void Tick(DateTime now)
        {
            Window w = due.Window;
            if (due.LastCall && !Urgent && now >= Schedule.FinalCall(w))
            {
                Urgent = true;
                BackColor = Yes.BackColor = No.BackColor = Ui.Urgent;
                ForeColor = Yes.ForeColor = No.ForeColor = Color.White;
                Invalidate(true);
            }
            if (due.LastCall)
            {
                // Say what closing does: before the final call, the alert will be back.
                string no = now < Schedule.FinalCall(w) ? "فكّرني تاني قبلها بـ " + Ui.Minutes(Schedule.FinalMinutes) : "اقفل التنبيه";
                if (no != No.Text) { No.Text = no; No.Width = TextRenderer.MeasureText(no, No.Font).Width + No.Height; PlaceNo(); }
            }
            string s = !due.LastCall ? "الأذان أذّن الساعة " + Ui.Clock(w.Start) + ". قوم صلّي."
                : now >= w.End ? "وقت " + w.Name + " خرج الساعة " + Ui.Clock(w.End)
                : Urgent ? w.Name + (w.Id == Prayer.Dhuhr && w.Name == "الجمعة" ? " هتفوتك" : " هيفوتك") + ". قوم صلّي دلوقتي."
                : "فاضل " + Ui.Countdown(w.End - now) + " على " + w.Until + ". قوم صلّي دلوقتي.";
            if (s != Line) { Line = s; Invalidate(lineBox); }
            string big = Urgent && now < w.End ? Ui.Countdown(w.End - now) : w.Name;
            if (big != Big) { Big = big; Invalidate(nameBox); }
            if (due.LastCall)
            {
                double left = Math.Max(0, Math.Min(1, (w.End - now).TotalMinutes / lead)), up = w.Id == Prayer.Fajr ? 1 - left : left;
                int y = horizon + radius - (int)(2 * radius * up);
                if (y != discY) { discY = y; Invalidate(new Rectangle(discX - radius - 2, horizon - 2 * radius - 2, 2 * radius + 4, 2 * radius + 4)); }
            }
            if (Visible) Native.Pin(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (due.LastCall)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var disc = new SolidBrush(Ui.Disc(Urgent && due.Window.Id != Prayer.Isha ? Prayer.Fajr : due.Window.Id))) g.FillEllipse(disc, discX - radius, discY - radius, 2 * radius, 2 * radius);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
                using (var ground = new SolidBrush(Urgent ? Ui.Mix(Ui.Urgent, Ui.Ink, 0.35) : Ui.Ground(due.Window.Id))) g.FillRectangle(ground, 0, horizon, Width, Height - horizon);
            }
            Ui.BigText(e.Graphics, Big, nameFont, nameBox, ForeColor);
            Ui.Text(e.Graphics, Line, lineFont, lineBox, ForeColor, TextFormatFlags.Right);
        }

        // Opens without taking focus, so a key you are typing can't answer it by accident.
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x8 | 0x80; return p; } } // topmost, not in Alt+Tab

        // Alt+F4 is not an answer.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !answered) e.Cancel = true;
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { nameFont.Dispose(); lineFont.Dispose(); Yes.Font.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
