using System;

namespace Changbyeon
{
    /// <summary>게임 속 시각. 월, 일, 시각은 지금 이 컴퓨터의 것이고 연도만 2001년입니다.</summary>
    public static class GameClock
    {
        public const int Year = 2001;
        const string Days = "일월화수목금토";

        public static DateTime Now => In2001(DateTime.Now);

        /// <summary>2001년에는 2월 29일이 없으므로 그날은 2월 28일로 보입니다.</summary>
        public static DateTime In2001(DateTime real)
        {
            int day = Math.Min(real.Day, DateTime.DaysInMonth(Year, real.Month));
            return new DateTime(Year, real.Month, day).Add(real.TimeOfDay);
        }

        /// <summary>2001년 달력에서의 요일.</summary>
        public static string Day(DateTime t) => Days[(int)t.DayOfWeek].ToString();
    }
}
