using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Salah")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Salah
{
    /// Lives in the tray. Windows exist only while they are on screen.
    class App : ApplicationContext
    {
        public static readonly int[] Leads = { 5, 10, 15, 20, 30 };
        public City City = City.All[0];
        public int Lead = 20;
        public bool AtAdhan = true;

        public MainForm Main;
        public Due Current; // the reminder on screen; it stays until it is answered
        public readonly List<AlertForm> Alerts = new List<AlertForm>();

        readonly string dir;
        readonly TimeSpan offset;
        readonly Dictionary<string, Answer> answers = new Dictionary<string, Answer>();
        readonly NotifyIcon tray;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly SynchronizationContext ui;

        public App(string dataDir, TimeSpan clockOffset)
        {
            dir = dataDir; offset = clockOffset;
            if (SynchronizationContext.Current == null) SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            ui = SynchronizationContext.Current;
            Load();
            tray = new NotifyIcon { Icon = IconArt.Make(SystemInformation.SmallIconSize.Width), Visible = true };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
            tray.ContextMenu = new ContextMenu(new[] {
                new MenuItem("افتح المواقيت", delegate { ShowMain(); }),
                new MenuItem("-"),
                new MenuItem("اقفل البرنامج", delegate { ExitThread(); }),
            });
            SystemEvents.PowerModeChanged += OnPower;
            SystemEvents.TimeChanged += OnTime;
            SystemEvents.DisplaySettingsChanged += OnDisplays;
            timer.Tick += delegate { Tick(); };
            Tick();
        }

        public DateTime Now { get { return DateTime.UtcNow + offset; } }
        void OnPower(object s, PowerModeChangedEventArgs e) { ui.Post(delegate { Tick(); }, null); }
        void OnTime(object s, EventArgs e) { ui.Post(delegate { TimeZoneInfo.ClearCachedData(); Tick(); }, null); }
        void OnDisplays(object s, EventArgs e) { ui.Post(delegate { Due d = Current; if (d != null) { CloseAlerts(); Open(d); } }, null); }
        public void PostShowMain() { ui.Post(delegate { ShowMain(); }, null); }

        public void Tick()
        {
            DateTime now = Now;
            Due due = Schedule.DueAt(now, City, Lead, AtAdhan, answers);
            // A last call replaces an unanswered adhan reminder. An unanswered last call stays, even after the time is out.
            bool replace = due != null && (Current == null || (!Current.LastCall && (due.LastCall || due.Window.Key != Current.Window.Key)));
            if (replace) { CloseAlerts(); Open(due); }
            foreach (AlertForm f in Alerts) f.Tick(now);

            Window[] day = Schedule.DayAt(now, City);
            if (Main != null) Main.Show(now, day);
            Window w = Array.Find(day, x => x.Contains(now));
            tray.Text = w != null ? w.Name + ": ينتهي " + Ui.Clock(w.End) : day[1].Name + " " + Ui.Clock(day[1].Start);

            // Every second only while a countdown is on screen; otherwise sleep until the next change, 30 seconds at most.
            double wait = 30000;
            if (Current != null) wait = 1000;
            else
                foreach (Window x in day)
                    foreach (DateTime t in new[] { x.Start, x.End, x.End.AddMinutes(-Lead), Schedule.FinalCall(x) })
                        if (t > now) wait = Math.Min(wait, (t - now).TotalMilliseconds + 20);
            timer.Stop();
            timer.Interval = Math.Max(20, (int)wait);
            timer.Start();
        }

        void Open(Due due)
        {
            Current = due;
            foreach (Screen s in due.LastCall ? Screen.AllScreens : new[] { Screen.PrimaryScreen })
            {
                var f = new AlertForm(due, s, Lead, Answered);
                Alerts.Add(f);
                f.Tick(Now);
                f.Show();
            }
        }
        void CloseAlerts()
        {
            Current = null;
            foreach (AlertForm f in Alerts) f.Dispose();
            Alerts.Clear();
        }
        void Answered(bool yes)
        {
            Due d = Current;
            if (d == null) return;
            Answer a = yes ? Answer.Prayed : d.LastCall ? Answer.ClosedLastCall : Answer.LaterAtAdhan;
            // Closed in the last minutes: that was the final call, so it doesn't come back.
            if (!yes && d.LastCall && Now >= Schedule.FinalCall(d.Window)) a |= Answer.ClosedFinalCall;
            Mark(d.Window, a, true);
            // Let the click finish before its window goes away.
            foreach (AlertForm f in Alerts) f.Hide();
            ui.Post(delegate { CloseAlerts(); Tick(); }, null);
        }

        public Answer Get(Window w) { Answer a; answers.TryGetValue(w.Key, out a); return a; }
        public bool Prayed(Window w) { return (Get(w) & Answer.Prayed) != 0; }
        void Mark(Window w, Answer flag, bool on)
        {
            answers[w.Key] = on ? Get(w) | flag : Get(w) & ~flag;
            string oldest = Schedule.ToCairo(Now).AddDays(-7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            foreach (string k in answers.Keys.Where(k => string.CompareOrdinal(k, oldest) < 0).ToList()) answers.Remove(k);
            Save("answers.txt", answers.Select(p => p.Key + "=" + (int)p.Value));
        }
        public void TogglePrayed(Window w)
        {
            bool on = !Prayed(w);
            Mark(w, Answer.Prayed, on);
            if (on && Current != null && Current.Window.Key == w.Key) CloseAlerts();
            Tick();
        }

        public void ShowMain()
        {
            if (Main == null)
            {
                Main = new MainForm(this);
                Main.FormClosed += delegate { Main = null; };
                Main.Show(Now, Schedule.DayAt(Now, City));
                Main.Show();
            }
            if (Main.WindowState == FormWindowState.Minimized) Main.WindowState = FormWindowState.Normal;
            Main.Activate();
        }

        // Settings and answers: small "key=value" text files.
        IEnumerable<string[]> Lines(string name)
        {
            try { return File.ReadAllLines(Path.Combine(dir, name)).Select(l => l.Split('=')).Where(p => p.Length == 2).ToArray(); }
            catch (IOException) { return new string[0][]; }
            catch (UnauthorizedAccessException) { return new string[0][]; }
        }
        void Save(string name, IEnumerable<string> lines)
        {
            try { Directory.CreateDirectory(dir); File.WriteAllLines(Path.Combine(dir, name), lines, new UTF8Encoding(false)); }
            catch (IOException) { } // the answer still counts until the app closes
            catch (UnauthorizedAccessException) { }
        }
        void Load()
        {
            int n;
            foreach (string[] p in Lines("settings.txt"))
            {
                if (p[0] == "city") City = City.Find(p[1]);
                if (p[0] == "lead" && int.TryParse(p[1], out n) && Leads.Contains(n)) Lead = n;
                if (p[0] == "atAdhan") AtAdhan = p[1] == "1";
            }
            foreach (string[] p in Lines("answers.txt")) if (int.TryParse(p[1], out n)) answers[p[0]] = (Answer)n;
        }
        public void SaveSettings()
        {
            Save("settings.txt", new[] { "city=" + City.Id, "lead=" + Lead, "atAdhan=" + (AtAdhan ? 1 : 0) });
            Tick();
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool AutoStart
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Salah") != null; }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                    if (value) k.SetValue("Salah", "\"" + Application.ExecutablePath + "\" --hidden");
                    else k.DeleteValue("Salah", false);
            }
        }

        protected override void ExitThreadCore()
        {
            timer.Dispose();
            SystemEvents.PowerModeChanged -= OnPower;
            SystemEvents.TimeChanged -= OnTime;
            SystemEvents.DisplaySettingsChanged -= OnDisplays;
            CloseAlerts();
            tray.Dispose();
            base.ExitThreadCore();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            // One copy at a time; opening it again shows the window of the running one.
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\Salah.Show", out first))
            {
                if (!first) { signal.Set(); return; }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                var app = new App(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Salah"), TimeSpan.Zero);
                ThreadPool.RegisterWaitForSingleObject(signal, delegate { app.PostShowMain(); }, null, -1, false);
                if (!args.Contains("--hidden")) app.ShowMain();
                Application.Run(app);
            }
        }
    }
}
