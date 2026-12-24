using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Salah
{
    /// Usage: Tests.exe times <expected.csv> | rules | ui <last|again|over|adhan> <shots dir> | idle | docs <docs dir>
    static class Tests
    {
        static int failed;
        static void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FAIL " + what); } }
        static void Wait(double seconds) { var s = Stopwatch.StartNew(); while (s.Elapsed.TotalSeconds < seconds) { Application.DoEvents(); System.Threading.Thread.Sleep(10); } }

        [STAThread]
        static int Main(string[] a)
        {
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            if (a[0] == "times") TimesMatch(a[1]);
            if (a[0] == "rules") Rules();
            if (a[0] == "ui") UiRun(a[1], a[2]);
            if (a[0] == "idle") Idle();
            if (a[0] == "docs") Docs(a[1]);
            Console.WriteLine(string.Join(" ", a.Take(2).Select(Path.GetFileName)) + (failed == 0 ? ": ok" : ": " + failed + " failed"));
            return failed == 0 ? 0 : 1;
        }

        static void TimesMatch(string csv)
        {
            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            int n = 0;
            foreach (string line in File.ReadLines(csv))
            {
                string[] p = line.Split(',');
                DateTime[] t = Times.For(DateTime.ParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture), City.Find(p[0]));
                for (int i = 0; i < 6; i++, n++)
                {
                    Check((t[i] - epoch).TotalMinutes == double.Parse(p[2 + i]), p[0] + " " + p[1] + " time " + i);
                    Check(Schedule.ToCairo(t[i]).ToString("HH:mm") == p[8 + i], p[0] + " " + p[1] + " local clock " + i);
                }
            }
            Console.WriteLine(n + " times compared");
            // What Google showed for El Shorouk on this day.
            Check(string.Join(" ", Times.For(new DateTime(2026, 12, 22), City.Find("shorouk")).Select(x => Schedule.ToCairo(x).ToString("HH:mm"))) == "05:13 06:46 11:52 14:40 16:58 18:22", "same as Google for El Shorouk");
            Check(n > 10000, "enough times compared");
        }

        static readonly City Cairo = City.All[0];
        static readonly Window[] Day = Schedule.Day(new DateTime(2026, 12, 22), Cairo);

        static void Rules()
        {
            var none = new Dictionary<string, Answer>();
            Func<DateTime, bool, Dictionary<string, Answer>, Due> due = (t, adhan, ans) => Schedule.DueAt(t, Cairo, 10, adhan, ans);
            foreach (Window w in Day)
            {
                Check(due(w.End.AddMinutes(-10).AddSeconds(-1), false, none) == null, w.Key + " quiet before the last call");
                Due d = due(w.End.AddMinutes(-10), false, none);
                Check(d != null && d.LastCall && d.Window.Key == w.Key, w.Key + " last call 10 minutes before the end");
                var ans = new Dictionary<string, Answer> { { w.Key, Answer.Prayed } };
                Check(due(w.End.AddMinutes(-5), true, ans) == null, w.Key + " prayed: no reminder");
                ans[w.Key] = Answer.ClosedLastCall;
                Check(due(w.End.AddMinutes(-5).AddSeconds(-1), true, ans) == null, w.Key + " closed: quiet until the final call");
                d = due(w.End.AddMinutes(-5), true, ans);
                Check(d != null && d.LastCall && d.Window.Key == w.Key, w.Key + " closed but not prayed: back 5 minutes before the end");
                ans[w.Key] = Answer.ClosedLastCall | Answer.ClosedFinalCall;
                Check(due(w.End.AddMinutes(-4), true, ans) == null, w.Key + " final call closed: no more reminders");
                ans[w.Key] = Answer.ClosedLastCall | Answer.Prayed;
                Check(due(w.End.AddMinutes(-5), true, ans) == null, w.Key + " prayed after the first alert: no final call");
                Check(Schedule.DueAt(w.End.AddMinutes(-5), Cairo, 5, false, none).LastCall, w.Key + " works with the 5-minute setting");
                ans[w.Key] = Answer.LaterAtAdhan;
                Check(due(w.Start, false, none) == null, w.Key + " adhan reminder is off by default");
                Check(!due(w.Start, true, none).LastCall, w.Key + " adhan reminder when on");
                Check(due(w.Start.AddMinutes(1), true, ans) == null, w.Key + " later: quiet");
                Check(due(w.End.AddMinutes(-10), true, ans).LastCall, w.Key + " later: last call still comes");
            }
            Check(due(Day[0].End.AddMinutes(1), true, none) == null, "nothing between sunrise and Dhuhr");
            Check(Schedule.DayAt(Day[4].End.AddMinutes(-5), Cairo)[4].Key == Day[4].Key, "Isha keeps its day after midnight");
            Check(Schedule.Day(new DateTime(2026, 12, 25), Cairo)[1].Name == "الجمعة", "Friday");
        }

        static string TempDir() { string d = Path.Combine(Path.GetTempPath(), "salah-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
        static void Shot(Form f, string path) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size)); b.Save(path); } }

        // The real app with a pretend clock and its own data folder.
        static void UiRun(string mode, string shots)
        {
            Directory.CreateDirectory(shots);
            string dir = TempDir();
            Window asr = Day[2];
            DateTime at = mode == "last" ? asr.End.AddMinutes(-9) : mode == "again" ? asr.End.AddMinutes(-5).AddSeconds(-9) : mode == "over" ? asr.End.AddSeconds(-3) : asr.Start.AddMinutes(1);
            File.WriteAllText(Path.Combine(dir, "settings.txt"), "city=cairo\nlead=10\natAdhan=" + (mode == "adhan" ? 1 : 0));
            IntPtr focus = GetForegroundWindow();
            var app = new App(dir, at - DateTime.UtcNow);
            Wait(1);
            Check(app.Alerts.Count == (mode == "adhan" ? 1 : Screen.AllScreens.Length), "alert on every screen");
            AlertForm f = app.Alerts[0];
            Check(f.Visible && (GetWindowLong(f.Handle, -20) & 8) != 0, "alert is visible and topmost");
            Check(GetForegroundWindow() != f.Handle, "alert did not take focus");
            Check(focus != IntPtr.Zero, "had a foreground window to compare with");
            string before = f.Line;
            f.Close(); // what Alt+F4 does
            Wait(3);
            Check(!f.IsDisposed && f.Visible && app.Current != null, "alert stays after Alt+F4 and with time passing");
            if (mode != "adhan") Check(f.Line != before, "countdown moves");
            if (mode == "last") Check(!f.Urgent && f.Big == asr.Name, "the first alert has the normal look");
            if (mode == "over") Check(f.Line.Contains("خرج"), "says the time is out, and stays");
            Shot(f, Path.Combine(shots, "alert-" + mode + ".png"));
            (mode == "last" ? f.Yes : f.No).PerformClick();
            Wait(1.5);
            Check(app.Current == null && app.Alerts.Count == 0 && f.IsDisposed, "answer closes it");
            Answer want = mode == "last" ? Answer.Prayed : mode == "again" ? Answer.ClosedLastCall : mode == "over" ? Answer.ClosedLastCall | Answer.ClosedFinalCall : Answer.LaterAtAdhan;
            Check(File.ReadAllText(Path.Combine(dir, "answers.txt")).Trim() == asr.Key + "=" + (int)want, "answer is saved");
            if (mode == "again")
            {
                Wait(5);
                Check(app.Current != null && app.Alerts.Count == Screen.AllScreens.Length, "closed but not prayed: the alert is back 5 minutes before the end");
                if (app.Alerts.Count > 0)
                {
                    AlertForm final = app.Alerts[0];
                    string left = final.Big;
                    Check(final.Urgent && left.Contains(":"), "the final alert is urgent, with a big countdown");
                    Wait(1.2);
                    Check(final.Big != left, "the big countdown moves");
                    Shot(final, Path.Combine(shots, "alert-final.png"));
                    final.No.PerformClick();
                }
                Wait(3);
                Check(app.Current == null, "the final call closes for good");
                Check(File.ReadAllText(Path.Combine(dir, "answers.txt")).Trim() == asr.Key + "=12", "final answer is saved");
            }
            app.ShowMain();
            Wait(0.5);
            Shot(app.Main, Path.Combine(shots, "main-" + mode + ".png"));
            if (mode == "last")
            {
                app.Main.TopMost = true; Wait(0.5);
                using (var b = new Bitmap(app.Main.Width, app.Main.Height))
                using (Graphics g = Graphics.FromImage(b)) { g.CopyFromScreen(app.Main.Location, Point.Empty, b.Size); b.Save(Path.Combine(shots, "real.png")); }
                app.Main.ShowSettings(true); Wait(0.3);
                Shot(app.Main, Path.Combine(shots, "settings.png"));
                app.Main.ShowSettings(false);
                // Every prayer's look.
                foreach (Window w in Day)
                {
                    app.Main.Show(w.End.AddMinutes(-40), Day); Wait(0.1);
                    Shot(app.Main, Path.Combine(shots, "main-" + w.Id + ".png"));
                    using (var x = new AlertForm(new Due { LastCall = true, Window = w }, Screen.PrimaryScreen, 20, delegate { })) { x.Tick(w.End.AddMinutes(-9)); x.Show(); Wait(0.1); Shot(x, Path.Combine(shots, "alert-" + w.Id + ".png")); }
                }
            }
            app.Main.Close();
            Check(app.Main == null, "closing the window frees it");
            app.ExitThread();
            Directory.Delete(dir, true);
        }

        // The README's pictures, taken from the screen over a blank backdrop so nothing else is in them.
        static void Docs(string to)
        {
            Directory.CreateDirectory(to);
            string dir = TempDir();
            File.WriteAllText(Path.Combine(dir, "answers.txt"), Day[0].Key + "=1\n" + Day[1].Key + "=1");
            var app = new App(dir, Day[2].Start.AddMinutes(75) - DateTime.UtcNow);
            foreach (AlertForm f in app.Alerts.ToArray()) f.No.PerformClick();
            Wait(0.3);
            using (var back = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = Screen.PrimaryScreen.Bounds, BackColor = Color.White, TopMost = true, ShowInTaskbar = false })
            {
                back.Show();
                app.ShowMain();
                app.Main.TopMost = true;
                Wait(0.8);
                Grab(Rectangle.Inflate(app.Main.Bounds, -4, -4), Path.Combine(to, "window.png"));
                app.Main.ShowSettings(true); Wait(0.3);
                Grab(Rectangle.Inflate(app.Main.Bounds, -4, -4), Path.Combine(to, "settings.png"));
                app.Main.Close();
                using (var card = new AlertForm(new Due { Window = Day[3] }, Screen.PrimaryScreen, 20, delegate { })) { card.Tick(Day[3].Start); card.Show(); Wait(0.3); Grab(card.Bounds, Path.Combine(to, "adhan.png")); }
            }
            foreach (int i in new[] { 0, 2, 3, 4, 5 }) // 5: the final alert
                using (var x = new AlertForm(new Due { LastCall = true, Window = Day[i == 5 ? 2 : i] }, Screen.PrimaryScreen, 20, delegate { }))
                {
                    x.Tick(i == 5 ? Day[2].End.AddSeconds(-272) : Day[i].End.AddMinutes(-9)); x.Show(); Wait(0.3);
                    using (var full = new Bitmap(x.Width, x.Height))
                    {
                        x.DrawToBitmap(full, new Rectangle(Point.Empty, x.Size));
                        using (var small = new Bitmap(1600, 1600 * x.Height / x.Width))
                        using (Graphics g = Graphics.FromImage(small))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            g.DrawImage(full, new Rectangle(Point.Empty, small.Size));
                            small.Save(Path.Combine(to, "alert-" + (i == 5 ? "final" : Day[i].Id.ToString().ToLowerInvariant()) + ".png"));
                        }
                    }
                }
            using (Bitmap icon = IconArt.Draw(192)) icon.Save(Path.Combine(to, "logo.png"));
            app.ExitThread();
            Directory.Delete(dir, true);
        }
        static void Grab(Rectangle r, string path)
        {
            using (var b = new Bitmap(r.Width, r.Height)) using (Graphics g = Graphics.FromImage(b)) { g.CopyFromScreen(r.Location, Point.Empty, r.Size); b.Save(path); }
        }

        // Cost in the background after an alert and the window have been opened and closed.
        static void Idle()
        {
            string dir = TempDir();
            var app = new App(dir, Day[2].End.AddMinutes(-9) - DateTime.UtcNow);
            Wait(1);
            app.Alerts[0].Yes.PerformClick();
            Wait(0.5);
            app.ShowMain(); Wait(0.5); app.Main.Close();
            Process p = Process.GetCurrentProcess();
            TimeSpan cpu = p.TotalProcessorTime;
            var end = DateTime.UtcNow.AddSeconds(35);
            var stop = new System.Windows.Forms.Timer { Interval = 35000 };
            stop.Tick += delegate { app.ExitThread(); };
            stop.Start();
            Application.Run(app);
            p.Refresh();
            Console.WriteLine("private {0:0.0} MB, working set {1:0.0} MB, CPU in 35 s: {2:0} ms", p.PrivateMemorySize64 / 1048576.0, p.WorkingSet64 / 1048576.0, (p.TotalProcessorTime - cpu).TotalMilliseconds);
            Directory.Delete(dir, true);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    }
}
