namespace CatholicConnect.Unified
{
    /// <summary>
    /// The seven USA time zones a diocese can be set to (IANA ids, the form the database and the apps store) and the conversion of diocese-local calendar days to UTC
    /// instants. System timestamps stay UTC in the database; a day filter is turned into a half-open UTC range here, by the zone rules (daylight saving included, no
    /// fixed offset anywhere). The IANA id is tried first, then its Windows id, so it works on IIS with or without ICU time zone data.
    /// </summary>
    public static class UsaTimeZones
    {
        /// <summary>
        /// One supported zone.
        /// </summary>
        /// <param name="Id">The IANA id stored in dbo.Diocese.TimeZoneId.</param>
        /// <param name="WindowsId">The Windows id of the same zone.</param>
        /// <param name="Name">The name shown to people.</param>
        public sealed record Entry(string Id, string WindowsId, string Name);

        /// <summary>
        /// The supported zones, in the order a dropdown lists them.
        /// </summary>
        public static readonly IReadOnlyList<Entry> All =
        [
            new("America/New_York", "Eastern Standard Time", "Eastern Time"),
            new("America/Chicago", "Central Standard Time", "Central Time"),
            new("America/Denver", "Mountain Standard Time", "Mountain Time"),
            new("America/Phoenix", "US Mountain Standard Time", "Mountain Time - Arizona"),
            new("America/Los_Angeles", "Pacific Standard Time", "Pacific Time"),
            new("America/Anchorage", "Alaskan Standard Time", "Alaska Time"),
            new("Pacific/Honolulu", "Hawaiian Standard Time", "Hawaii Time")
        ];

        /// <summary>
        /// The longest zone id (dbo.Diocese.TimeZoneId nvarchar(50)).
        /// </summary>
        public const int IdMaxLength = 50;

        /// <summary>
        /// Whether the id is one of the seven supported USA zones (the only values a diocese may be set to).
        /// </summary>
        /// <param name="id">The IANA id.</param>
        /// <returns>True when it is supported.</returns>
        public static bool IsSupported(string? id)
        {
            return id is not null && All.Any(entry => string.Equals(entry.Id, id, StringComparison.Ordinal));
        }

        /// <summary>
        /// Finds the zone of an id on this machine: a supported USA zone by its IANA id, then by its Windows id; any other id only as a fallback zone (a viewer's browser
        /// zone). Returns false, never throws, for an unknown or damaged id.
        /// </summary>
        /// <param name="id">The IANA id.</param>
        /// <param name="zone">The zone found.</param>
        /// <returns>True when the zone exists.</returns>
        public static bool TryGetTimeZone(string? id, out TimeZoneInfo zone)
        {
            zone = TimeZoneInfo.Utc;
            if (string.IsNullOrWhiteSpace(id) || id.Length > IdMaxLength)
            {
                return false;
            }

            var entry = All.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));
            foreach (string candidate in entry is null ? [id] : new[] { entry.Id, entry.WindowsId })
            {
                try
                {
                    zone = TimeZoneInfo.FindSystemTimeZoneById(candidate);
                    return true;
                }
                catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
                {
                    continue;
                }
            }

            return false;
        }

        /// <summary>
        /// The UTC instant at which a local calendar day starts in the zone. A day whose midnight does not exist (a zone that changes the clock at midnight) starts at the
        /// first valid local time of that day; an ambiguous midnight takes the earlier instant.
        /// </summary>
        /// <param name="localDate">The calendar day (the time of day is ignored).</param>
        /// <param name="zone">The zone.</param>
        /// <returns>The UTC instant, kind Utc.</returns>
        public static DateTime LocalDayStartToUtc(DateTime localDate, TimeZoneInfo zone)
        {
            ArgumentNullException.ThrowIfNull(zone);
            var local = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(local))
            {
                local = local.AddMinutes(1);
            }

            if (zone.IsAmbiguousTime(local))
            {
                return DateTime.SpecifyKind(local - zone.GetAmbiguousTimeOffsets(local).Max(), DateTimeKind.Utc);
            }

            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }

        /// <summary>
        /// Turns a diocese-local day range into a half-open UTC range: the lower bound is the start of the From day (inclusive), the upper bound is the start of the day after
        /// the To day (exclusive). A day with 23 or 25 hours is handled by the zone rules. Either end may be missing.
        /// </summary>
        /// <param name="from">The first local day, or null.</param>
        /// <param name="to">The last local day, or null.</param>
        /// <param name="zone">The zone of the diocese.</param>
        /// <returns>The inclusive UTC lower bound and the exclusive UTC upper bound; each null when its day is null.</returns>
        public static (DateTime? FromUtc, DateTime? ToUtcExclusive) LocalDayRangeToUtc(DateTime? from, DateTime? to, TimeZoneInfo zone)
        {
            ArgumentNullException.ThrowIfNull(zone);
            DateTime? fromUtc = from is null ? null : LocalDayStartToUtc(from.Value, zone);
            DateTime? toUtc = to is null ? null : LocalDayStartToUtc(to.Value.Date.AddDays(1), zone);
            return (fromUtc, toUtc);
        }
    }
}
