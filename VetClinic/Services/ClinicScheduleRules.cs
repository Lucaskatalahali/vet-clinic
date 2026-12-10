using VetClinic.Models;

namespace VetClinic.Services
{
    internal static class ClinicScheduleRules
    {
        public static bool CoversInterval(
            IReadOnlyList<ClinicOpeningHours> openingHours,
            TimeOnly startTime,
            TimeOnly endTime)
        {
            // The caller supplies one weekday, ordered by opening time.
            var coveredUntil = startTime;

            foreach (var hours in openingHours)
            {
                if (hours.EndTime <= coveredUntil)
                {
                    continue;
                }

                // A gap, including a lunch break, interrupts continuous coverage.
                if (hours.StartTime > coveredUntil)
                {
                    return false;
                }

                coveredUntil = hours.EndTime;

                if (coveredUntil >= endTime)
                {
                    return true;
                }
            }

            return false;
        }
    }
}