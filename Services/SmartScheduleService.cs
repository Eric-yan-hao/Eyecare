using System;

namespace EyeCare.Services
{
    public static class SmartScheduleService
    {
        /// <summary>
        /// Calculates approximate sunrise and sunset hours (local time) from latitude, longitude, and date.
        /// </summary>
        public static void GetSunriseSunset(DateTime date, double latitude, double longitude, out TimeSpan sunrise, out TimeSpan sunset)
        {
            int dayOfYear = date.DayOfYear;
            double latRad = latitude * Math.PI / 180.0;

            // Solar declination
            double decl = 23.44 * Math.PI / 180.0 * Math.Sin(2.0 * Math.PI / 365.0 * (dayOfYear - 81));
            double cosH = -Math.Tan(latRad) * Math.Tan(decl);
            cosH = Math.Max(-0.99, Math.Min(0.99, cosH));

            double hourAngleDeg = Math.Acos(cosH) * 180.0 / Math.PI;
            double daylightHours = 2.0 * hourAngleDeg / 15.0;

            double tzOffset = TimeZoneInfo.Local.GetUtcOffset(date).TotalHours;
            double solarNoon = 12.0 + tzOffset - (longitude / 15.0);

            double sr = Math.Max(4.0, Math.Min(9.0, solarNoon - daylightHours / 2.0));
            double ss = Math.Max(16.0, Math.Min(21.5, solarNoon + daylightHours / 2.0));

            sunrise = TimeSpan.FromHours(sr);
            sunset = TimeSpan.FromHours(ss);
        }

        /// <summary>
        /// Computes smooth color temperature & brightness for Smart Mode at the given time.
        /// </summary>
        public static void EvaluateSmartTarget(
            DateTime now,
            double latitude,
            double longitude,
            int dayTemp,
            int dayBrightness,
            int nightTemp,
            int nightBrightness,
            out int targetTemp,
            out int targetBrightness)
        {
            TimeSpan sunrise, sunset;
            GetSunriseSunset(now.Date, latitude, longitude, out sunrise, out sunset);
            double currentHours = now.TimeOfDay.TotalHours;
            double srHours = sunrise.TotalHours;
            double ssHours = sunset.TotalHours;

            // 1-hour smooth transition window around sunrise and sunset
            const double transitionWindow = 1.0;
            double dayFactor;

            if (currentHours >= srHours + transitionWindow && currentHours <= ssHours - transitionWindow)
            {
                dayFactor = 1.0;
            }
            else if (currentHours < srHours - transitionWindow || currentHours > ssHours + transitionWindow)
            {
                dayFactor = 0.0;
            }
            else if (currentHours < srHours + transitionWindow)
            {
                double t = (currentHours - (srHours - transitionWindow)) / (2.0 * transitionWindow);
                dayFactor = SmoothStep(t);
            }
            else
            {
                double t = 1.0 - (currentHours - (ssHours - transitionWindow)) / (2.0 * transitionWindow);
                dayFactor = SmoothStep(t);
            }

            targetTemp = (int)Math.Round(nightTemp + (dayTemp - nightTemp) * dayFactor);
            targetBrightness = (int)Math.Round(nightBrightness + (dayBrightness - nightBrightness) * dayFactor);
        }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
