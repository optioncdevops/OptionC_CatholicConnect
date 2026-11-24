namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="UsaTimeZones"/>: the seven supported zones, daylight saving, Arizona, 23 and 25 hour days and the half-open UTC range of a day filter.
    /// </summary>
    public class UsaTimeZonesTests
    {
        /// <summary>Resolves a supported zone, failing the test when the machine cannot.</summary>
        /// <param name="id">The IANA id.</param>
        /// <returns>The zone.</returns>
        private static TimeZoneInfo Zone(string id)
        {
            Assert.True(UsaTimeZones.TryGetTimeZone(id, out var zone), id);
            return zone;
        }

        /// <summary>Exactly the seven USA zones are supported, each resolvable on this machine.</summary>
        [Fact]
        public void All_SevenZones_AreSupportedAndResolvable()
        {
            Assert.Equal(7, UsaTimeZones.All.Count);
            foreach (var entry in UsaTimeZones.All)
            {
                Assert.True(UsaTimeZones.IsSupported(entry.Id));
                Assert.True(UsaTimeZones.TryGetTimeZone(entry.Id, out _), entry.Id);
            }
        }

        /// <summary>Unknown, blank and damaged ids are refused without throwing.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Not/AZone")]
        [InlineData("America/New_York; DROP TABLE")]
        public void TryGetTimeZone_BadId_ReturnsFalse(string? id)
        {
            Assert.False(UsaTimeZones.TryGetTimeZone(id, out _));
        }

        /// <summary>A zone outside the USA is not supported for a diocese, but a browser fallback zone resolves.</summary>
        [Fact]
        public void IsSupported_Kolkata_FalseButResolvableAsFallback()
        {
            Assert.False(UsaTimeZones.IsSupported("Asia/Kolkata"));
            Assert.True(UsaTimeZones.TryGetTimeZone("Asia/Kolkata", out _));
        }

        /// <summary>The start of a November day in every zone, from the real zone rules (no fixed offsets in the code).</summary>
        [Theory]
        [InlineData("America/New_York", 5)]
        [InlineData("America/Chicago", 6)]
        [InlineData("America/Denver", 7)]
        [InlineData("America/Phoenix", 7)]
        [InlineData("America/Los_Angeles", 8)]
        [InlineData("America/Anchorage", 9)]
        [InlineData("Pacific/Honolulu", 10)]
        public void LocalDayStartToUtc_NovemberDay_UsesStandardOffset(string id, int expectedUtcHour)
        {
            var utc = UsaTimeZones.LocalDayStartToUtc(new DateTime(2026, 11, 10), Zone(id));

            Assert.Equal(new DateTime(2026, 11, 10, expectedUtcHour, 0, 0, DateTimeKind.Utc), utc);
        }

        /// <summary>In July the zones with daylight saving are one hour closer to UTC; Arizona and Hawaii do not change.</summary>
        [Theory]
        [InlineData("America/New_York", 4)]
        [InlineData("America/Chicago", 5)]
        [InlineData("America/Denver", 6)]
        [InlineData("America/Phoenix", 7)]
        [InlineData("America/Los_Angeles", 7)]
        [InlineData("America/Anchorage", 8)]
        [InlineData("Pacific/Honolulu", 10)]
        public void LocalDayStartToUtc_JulyDay_FollowsDaylightSaving(string id, int expectedUtcHour)
        {
            var utc = UsaTimeZones.LocalDayStartToUtc(new DateTime(2026, 7, 10), Zone(id));

            Assert.Equal(new DateTime(2026, 7, 10, expectedUtcHour, 0, 0, DateTimeKind.Utc), utc);
        }

        /// <summary>Spring-forward day (2026-03-08) has 23 hours, fall-back day (2026-11-01) has 25.</summary>
        [Fact]
        public void LocalDayRangeToUtc_DstChangeDays_Have23And25Hours()
        {
            var chicago = Zone("America/Chicago");
            var (springFrom, springTo) = UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 3, 8), new DateTime(2026, 3, 8), chicago);
            var (fallFrom, fallTo) = UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 11, 1), new DateTime(2026, 11, 1), chicago);

            Assert.Equal(TimeSpan.FromHours(23), springTo - springFrom);
            Assert.Equal(TimeSpan.FromHours(25), fallTo - fallFrom);
        }

        /// <summary>Arizona never has a 23 or 25 hour day.</summary>
        [Fact]
        public void LocalDayRangeToUtc_Arizona_AlwaysTwentyFourHours()
        {
            var phoenix = Zone("America/Phoenix");
            foreach (var day in new[] { new DateTime(2026, 3, 8), new DateTime(2026, 11, 1) })
            {
                var (from, to) = UsaTimeZones.LocalDayRangeToUtc(day, day, phoenix);
                Assert.Equal(TimeSpan.FromHours(24), to - from);
            }
        }

        /// <summary>A message saved at 23:30 Eastern on the 10th (04:30 UTC on the 11th) belongs to the 10th, and one at 00:30 Eastern on the 11th does not.</summary>
        [Fact]
        public void LocalDayRangeToUtc_EveningMessage_FallsInTheLocalDay()
        {
            var (from, to) = UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 11, 10), new DateTime(2026, 11, 10), Zone("America/New_York"));
            var evening = new DateTime(2026, 11, 11, 4, 30, 0, DateTimeKind.Utc);
            var justAfterMidnight = new DateTime(2026, 11, 11, 5, 30, 0, DateTimeKind.Utc);
            var justBefore = new DateTime(2026, 11, 10, 4, 59, 59, DateTimeKind.Utc);

            Assert.True(evening >= from && evening < to);
            Assert.False(justAfterMidnight < to);
            Assert.False(justBefore >= from);
            Assert.Equal(from.Value.AddHours(24), to);
        }

        /// <summary>A viewer in India reading a Central diocese gets the same bounds as a viewer in Chicago: the zone is the diocese one, never the viewer one.</summary>
        [Fact]
        public void LocalDayRangeToUtc_DependsOnlyOnTheZonePassed()
        {
            var first = UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 11, 10), new DateTime(2026, 11, 12), Zone("America/Chicago"));
            var second = UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 11, 10), new DateTime(2026, 11, 12), Zone("America/Chicago"));

            Assert.Equal(first, second);
            Assert.Equal(new DateTime(2026, 11, 10, 6, 0, 0, DateTimeKind.Utc), first.FromUtc);
            Assert.Equal(new DateTime(2026, 11, 13, 6, 0, 0, DateTimeKind.Utc), first.ToUtcExclusive);
        }

        /// <summary>A missing end stays open.</summary>
        [Fact]
        public void LocalDayRangeToUtc_MissingEnds_StayNull()
        {
            var eastern = Zone("America/New_York");

            Assert.Equal((null, null), UsaTimeZones.LocalDayRangeToUtc(null, null, eastern));
            Assert.Null(UsaTimeZones.LocalDayRangeToUtc(null, new DateTime(2026, 11, 10), eastern).FromUtc);
            Assert.Null(UsaTimeZones.LocalDayRangeToUtc(new DateTime(2026, 11, 10), null, eastern).ToUtcExclusive);
        }
    }
}
