namespace TickerTown
{
    /// <summary>
    /// Game calendar. Time is counted in minutes since 00:00 on day 0 (Saturday, Jan 1, Year 1).
    /// Years are 365 days with no leap years. Year 1 is pre-history (chart data); the story year is Year 2,
    /// starting on Monday, Jan 2 (<see cref="StartDay"/>).
    /// </summary>
    public static class Cal
    {
        public const int DayMin = 1440;
        public const int OpenMin = 9 * 60 + 30;
        public const int CloseMin = 16 * 60;
        public const int SessionMinutes = CloseMin - OpenMin; // 390

        static readonly int[] MonthDays = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
        static readonly string[] MonthNames = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        static readonly string[] MonthLong = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        static readonly string[] DayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        public static int Day(long minutes) => (int)(minutes / DayMin);
        public static int MinuteOfDay(long minutes) => (int)(minutes % DayMin);
        public static int Hour(long minutes) => MinuteOfDay(minutes) / 60;
        public static int Weekday(int day) => (day + 6) % 7; // 0 = Sunday; day 0 is a Saturday
        public const int StoryYear = 2;
        public static readonly int StartDay = DayOf(StoryYear, 0, 2);
        public static int Year(int day) => 1 + day / 365;
        public static int DayOfYear(int day) => day % 365;

        public static void MonthDay(int day, out int month, out int dom)
        {
            int d = DayOfYear(day);
            month = 0;
            while (month < 11 && d >= MonthDays[month]) { d -= MonthDays[month]; month++; }
            dom = d + 1;
        }

        public static int Month(int day) { MonthDay(day, out int m, out _); return m; }
        public static int Quarter(int day) => Month(day) / 3;

        /// <summary>Absolute day index for a given year (1-based), month (0-based) and day of month (1-based).</summary>
        public static int DayOf(int year, int month, int dom)
        {
            int d = (year - 1) * 365;
            for (int i = 0; i < month; i++) d += MonthDays[i];
            return d + dom - 1;
        }

        public static bool IsWeekend(int day) { int w = Weekday(day); return w == 0 || w == 6; }

        public static bool IsHoliday(int day)
        {
            MonthDay(day, out int m, out int dom);
            if (m == 0 && dom == 1) return true;   // New Year's Day
            if (m == 6 && dom == 4) return true;   // Founders' Day
            if (m == 11 && dom == 25) return true; // Winter Holiday
            if (m == 10 && Weekday(day) == 4 && dom >= 22 && dom <= 28) return true; // Harvest Day (4th Thu Nov)
            return false;
        }

        public static string HolidayName(int day)
        {
            MonthDay(day, out int m, out int dom);
            if (m == 0 && dom == 1) return "New Year's Day";
            if (m == 6 && dom == 4) return "Founders' Day";
            if (m == 11 && dom == 25) return "Winter Holiday";
            if (m == 10) return "Harvest Day";
            return "Holiday";
        }

        public static bool IsTradingDay(int day) => !IsWeekend(day) && !IsHoliday(day);

        public static bool MarketOpen(long minutes)
        {
            int day = Day(minutes), mod = MinuteOfDay(minutes);
            return IsTradingDay(day) && mod >= OpenMin && mod < CloseMin;
        }

        public static int NextTradingDay(int day)
        {
            do day++; while (!IsTradingDay(day));
            return day;
        }

        /// <summary>First trading day on or after the given day.</summary>
        public static int TradingDayOnOrAfter(int day)
        {
            while (!IsTradingDay(day)) day++;
            return day;
        }

        public static string MonthName(int m) => MonthNames[m];
        public static string MonthLongName(int m) => MonthLong[m];
        public static string WeekdayName(int day) => DayNames[Weekday(day)];

        public static string DateStr(int day)
        {
            MonthDay(day, out int m, out int dom);
            return DayNames[Weekday(day)] + " " + MonthNames[m] + " " + dom;
        }

        public static string ShortDate(int day)
        {
            MonthDay(day, out int m, out int dom);
            return MonthNames[m] + " " + dom;
        }

        public static string TimeStr(int minuteOfDay)
        {
            int h = minuteOfDay / 60, mi = minuteOfDay % 60;
            return (h < 10 ? "0" : "") + h + ":" + (mi < 10 ? "0" : "") + mi;
        }

        public static string HourStr(int hour)
        {
            int h = hour % 24;
            string ap = h < 12 ? "am" : "pm";
            int hh = h % 12; if (hh == 0) hh = 12;
            return hh + ap;
        }

        public static string Duration(int minutes)
        {
            if (minutes < 60) return minutes + "m";
            int h = minutes / 60, m = minutes % 60;
            return m == 0 ? h + "h" : h + "h" + m + "m";
        }
    }
}
