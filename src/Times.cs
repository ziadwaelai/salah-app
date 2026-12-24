using System;
using System.Collections.Generic;

namespace Salah
{
    public class City
    {
        public string Id, Name; public double Lat, Lng;
        public City(string id, string name, double lat, double lng) { Id = id; Name = name; Lat = lat; Lng = lng; }
        public override string ToString() { return Name; }

        public static readonly City[] All = {
            new City("cairo", "القاهرة", 30.0444, 31.2357), new City("giza", "الجيزة", 30.0131, 31.2089),
            new City("alexandria", "الإسكندرية", 31.2001, 29.9187), new City("mansoura", "المنصورة", 31.0409, 31.3785),
            new City("newcairo", "القاهرة الجديدة", 30.03, 31.47), new City("shorouk", "الشروق", 30.119, 31.6056),
            new City("madinaty", "مدينتي", 30.09, 31.66), new City("obour", "العبور", 30.23, 31.48),
            new City("capital", "العاصمة الإدارية", 30.01, 31.73), new City("october", "٦ أكتوبر", 29.97, 30.94),
            new City("ramadan", "العاشر من رمضان", 30.30, 31.74),
            new City("tanta", "طنطا", 30.7865, 31.0004), new City("zagazig", "الزقازيق", 30.5877, 31.502),
            new City("damietta", "دمياط", 31.4165, 31.8133), new City("portsaid", "بورسعيد", 31.2653, 32.3019),
            new City("ismailia", "الإسماعيلية", 30.5965, 32.2715), new City("suez", "السويس", 29.9668, 32.5498),
            new City("fayoum", "الفيوم", 29.3084, 30.8428), new City("minya", "المنيا", 28.0871, 30.7618),
            new City("assiut", "أسيوط", 27.1809, 31.1837), new City("sohag", "سوهاج", 26.5591, 31.6957),
            new City("qena", "قنا", 26.1551, 32.716), new City("luxor", "الأقصر", 25.6872, 32.6396),
            new City("aswan", "أسوان", 24.0889, 32.8998), new City("hurghada", "الغردقة", 27.2579, 33.8116),
            new City("sharm", "شرم الشيخ", 27.9158, 34.33), new City("matrouh", "مرسى مطروح", 31.3543, 27.2373),
        };
        public static City Find(string id) { return Array.Find(All, c => c.Id == id) ?? All[0]; }
    }

    /// Prayer times by the Egyptian General Authority of Survey rule (Fajr 19.5°, Isha 17.5°, standard Asr).
    /// The sun position follows Meeus, "Astronomical Algorithms"; a port of the MIT-licensed adhan library, checked by test/expected.csv.
    public static class Times
    {
        /// Fajr, sunrise, Dhuhr, Asr, Maghrib, Isha in UTC, to the minute.
        public static DateTime[] For(DateTime day, City c)
        {
            double jd = day.Date.ToOADate() + 2415018.5;
            Sun s = new Sun(jd), p = new Sun(jd - 1), n = new Sun(jd + 1);

            double m0 = Frac((s.Ra - c.Lng - s.Sidereal) / 360);
            double expected = Frac((12 - c.Lng / 15) / 24);
            if (m0 - expected > 0.5) m0 -= 1; else if (expected - m0 > 0.5) m0 += 1;

            double h = Unwind(s.Sidereal + 360.985647 * m0) + c.Lng - Unwind(Angles(s.Ra, p.Ra, n.Ra, m0));
            h -= 360 * Math.Round(h / 360);
            double noon = (m0 - h / 360) * 24;
            double asrAngle = Deg(Math.Atan(1 / (1 + Math.Tan(Rad(Math.Abs(c.Lat - s.Dec))))));

            double[] hours = {
                At(-19.5, false, m0, c, s, p, n), At(-50.0 / 60, false, m0, c, s, p, n), noon,
                At(asrAngle, true, m0, c, s, p, n), At(-50.0 / 60, true, m0, c, s, p, n), At(-17.5, true, m0, c, s, p, n)
            };
            var result = new DateTime[6];
            for (int i = 0; i < 6; i++)
            {
                double minutes = Math.Floor(Math.Floor(hours[i] * 3600) / 60 + 0.5);
                result[i] = DateTime.SpecifyKind(day.Date.AddMinutes(minutes), DateTimeKind.Utc);
            }
            return result;
        }

        /// The sun's height above the horizon in degrees.
        public static double Altitude(DateTime utc, City c)
        {
            var s = new Sun(utc.ToOADate() + 2415018.5);
            return Deg(Math.Asin(Sin(c.Lat) * Sin(s.Dec) + Cos(c.Lat) * Cos(s.Dec) * Cos(s.Sidereal + c.Lng - s.Ra)));
        }

        /// When the sun stands at the given altitude, in UTC hours.
        static double At(double altitude, bool afterNoon, double m0, City c, Sun s, Sun p, Sun n)
        {
            double cosH = (Sin(altitude) - Sin(c.Lat) * Sin(s.Dec)) / (Cos(c.Lat) * Cos(s.Dec));
            double h0 = Deg(Math.Acos(cosH));
            double m = afterNoon ? m0 + h0 / 360 : m0 - h0 / 360;
            double dec = s.Dec + m / 2 * ((n.Dec - p.Dec) + m * (n.Dec + p.Dec - 2 * s.Dec));
            double H = Unwind(s.Sidereal + 360.985647 * m) + c.Lng - Unwind(Angles(s.Ra, p.Ra, n.Ra, m));
            double alt = Deg(Math.Asin(Sin(c.Lat) * Sin(dec) + Cos(c.Lat) * Cos(dec) * Cos(H)));
            return (m + (alt - altitude) / (360 * Cos(dec) * Cos(c.Lat) * Sin(H))) * 24;
        }

        class Sun
        {
            public readonly double Dec, Ra, Sidereal;
            public Sun(double jd)
            {
                double T = (jd - 2451545) / 36525;
                double L0 = Unwind(280.4664567 + 36000.76983 * T + 0.0003032 * T * T);
                double Lp = Unwind(218.3165 + 481267.8813 * T);
                double node = Unwind(125.04452 - 1934.136261 * T + 0.0020708 * T * T + T * T * T / 450000);
                double M = Unwind(357.52911 + 35999.05029 * T - 0.0001537 * T * T);
                double center = (1.914602 - 0.004817 * T - 0.000014 * T * T) * Sin(M) + (0.019993 - 0.000101 * T) * Sin(2 * M) + 0.000289 * Sin(3 * M);
                double O = 125.04 - 1934.136 * T;
                double lambda = Unwind(L0 + center - 0.00569 - 0.00478 * Sin(O));
                double eps0 = 23.439291 - 0.013004167 * T - 0.0000001639 * T * T + 0.0000005036 * T * T * T;
                double eps = eps0 + 0.00256 * Cos(O);
                double dPsi = (-17.2 * Sin(node) - 1.32 * Sin(2 * L0) - 0.23 * Sin(2 * Lp) + 0.21 * Sin(2 * node)) / 3600;
                double dEps = (9.2 * Cos(node) + 0.57 * Cos(2 * L0) + 0.1 * Cos(2 * Lp) - 0.09 * Cos(2 * node)) / 3600;
                Dec = Deg(Math.Asin(Sin(eps) * Sin(lambda)));
                Ra = Unwind(Deg(Math.Atan2(Cos(eps) * Sin(lambda), Cos(lambda))));
                Sidereal = Unwind(280.46061837 + 360.98564736629 * (jd - 2451545) + 0.000387933 * T * T - T * T * T / 38710000) + dPsi * Cos(eps0 + dEps);
            }
        }

        static double Angles(double y2, double y1, double y3, double n)
        {
            double a = Unwind(y2 - y1), b = Unwind(y3 - y2);
            return y2 + n / 2 * (a + b + n * (b - a));
        }
        static double Frac(double v) { return v - Math.Floor(v); }
        static double Unwind(double a) { return a - 360 * Math.Floor(a / 360); }
        static double Rad(double d) { return d * Math.PI / 180; }
        static double Deg(double r) { return r * 180 / Math.PI; }
        static double Sin(double d) { return Math.Sin(Rad(d)); }
        static double Cos(double d) { return Math.Cos(Rad(d)); }
    }

    public enum Prayer { Fajr, Dhuhr, Asr, Maghrib, Isha }

    /// One prayer's time: from its adhan until the next one, except Fajr, which ends at sunrise.
    public class Window
    {
        public string Key, Name, Until, Next; public Prayer Id; public DateTime Start, End;
        public bool Contains(DateTime utc) { return utc >= Start && utc < End; }
    }

    [Flags] public enum Answer { None = 0, Prayed = 1, LaterAtAdhan = 2, ClosedLastCall = 4, ClosedFinalCall = 8 }

    public class Due { public bool LastCall; public Window Window; }

    public static class Schedule
    {
        /// If the full-screen alert was closed without praying, it comes back once, this many minutes before the end.
        public const int FinalMinutes = 5;
        public static DateTime FinalCall(Window w) { return w.End.AddMinutes(-FinalMinutes); }

        static readonly string[] Names = { "الفجر", "الظهر", "العصر", "المغرب", "العشاء" };
        static readonly TimeZoneInfo Egypt = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        public static DateTime ToCairo(DateTime utc) { return TimeZoneInfo.ConvertTimeFromUtc(utc, Egypt); }

        public static Window[] Day(DateTime day, City city)
        {
            DateTime[] t = Times.For(day, city);
            DateTime nextFajr = Times.For(day.AddDays(1), city)[0];
            DateTime[] starts = { t[0], t[2], t[3], t[4], t[5] }, ends = { t[1], t[3], t[4], t[5], nextFajr };
            var list = new Window[5];
            for (int i = 0; i < 5; i++)
                list[i] = new Window {
                    Key = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + "/" + (Prayer)i,
                    Id = (Prayer)i,
                    Name = i == 1 && day.DayOfWeek == DayOfWeek.Friday ? "الجمعة" : Names[i],
                    Until = i == 0 ? "الشروق" : Names[(i + 1) % 5],
                    Next = Names[(i + 1) % 5],
                    Start = starts[i], End = ends[i]
                };
            return list;
        }

        /// The day `utc` belongs to. Isha runs past midnight, so the old day lasts until Fajr.
        public static Window[] DayAt(DateTime utc, City city)
        {
            DateTime today = ToCairo(utc).Date;
            Window[] list = Day(today, city);
            return utc < list[0].Start ? Day(today.AddDays(-1), city) : list;
        }

        /// The reminder that should be on screen now, or null.
        public static Due DueAt(DateTime utc, City city, int lead, bool atAdhan, Dictionary<string, Answer> answers)
        {
            Window w = Array.Find(DayAt(utc, city), x => x.Contains(utc));
            if (w == null) return null;
            Answer a; answers.TryGetValue(w.Key, out a);
            if ((a & Answer.Prayed) != 0) return null;
            if (utc >= FinalCall(w)) return (a & Answer.ClosedFinalCall) != 0 ? null : new Due { LastCall = true, Window = w };
            if (utc >= w.End.AddMinutes(-lead)) return (a & Answer.ClosedLastCall) != 0 ? null : new Due { LastCall = true, Window = w };
            return atAdhan && (a & Answer.LaterAtAdhan) == 0 ? new Due { Window = w } : null;
        }
    }
}
