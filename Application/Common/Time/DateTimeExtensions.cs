using System;

namespace Application.Common.Time
{
    public static class DateTimeExtensions
    {
        /// <summary>
        /// Normalizes a DateTime to UTC. Local times are converted via ToUniversalTime();
        /// Unspecified kinds are treated as UTC without shifting by the server's local offset.
        /// </summary>
        public static DateTime NormalizeToUtc(this DateTime dateTime) => dateTime.Kind switch
        {
            DateTimeKind.Utc => dateTime,
            DateTimeKind.Local => dateTime.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
        };

        public static DateTime? NormalizeToUtc(this DateTime? dateTime) =>
            dateTime?.NormalizeToUtc();
    }
}
