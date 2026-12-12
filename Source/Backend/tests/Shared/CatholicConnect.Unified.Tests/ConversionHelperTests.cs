namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ConversionHelper"/>: forgiving conversions and invariant-culture date formatting.
    /// </summary>
    public class ConversionHelperTests
    {
        private static readonly TimeZoneInfo _plusFiveThirty = TimeZoneInfo.CreateCustomTimeZone("test-plus-5-30", TimeSpan.FromMinutes(330), "Plus 5:30", "Plus 5:30");

        [Theory]
        [InlineData(null, "")]
        [InlineData("text", "text")]
        [InlineData(12, "12")]
        [InlineData(true, "True")]
        [InlineData(1.5, "1.5")]
        public void ToText_Value_ReturnsInvariantText(object? value, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToText(value));
        }

        [Fact]
        public void ToDateOnly_DateTime_DropsTheTime()
        {
            Assert.Equal(new DateOnly(2008, 2, 29), ConversionHelper.ToDateOnly(new DateTime(2008, 2, 29, 23, 15, 0, DateTimeKind.Utc)));
        }

        [Theory]
        [InlineData("00:00", 0, 0)]
        [InlineData("09:30", 9, 30)]
        [InlineData("23:59", 23, 59)]
        public void ToTimeOnlyNull_TextInTheFormat_ReturnsTheTime(string text, int hour, int minute)
        {
            Assert.Equal(new TimeOnly(hour, minute), ConversionHelper.ToTimeOnlyNull(text, "HH:mm"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("24:00")]
        [InlineData("9:30 PM")]
        [InlineData("12:60")]
        public void ToTimeOnlyNull_BadText_ReturnsNull(string? text)
        {
            Assert.Null(ConversionHelper.ToTimeOnlyNull(text, "HH:mm"));
        }
        [Theory]
        [InlineData("2095-03-04", 2095, 3, 4)]
        [InlineData("1900-01-01", 1900, 1, 1)]
        public void ToDateOnlyNull_TextInTheFormat_ReturnsTheDate(string text, int year, int month, int day)
        {
            Assert.Equal(new DateOnly(year, month, day), ConversionHelper.ToDateOnlyNull(text, "yyyy-MM-dd"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("04/03/2095")]
        [InlineData("2095-13-45")]
        [InlineData("2095-03-04 10:00")]
        [InlineData("45000")]
        public void ToDateOnlyNull_TextNotInTheFormat_ReturnsNullNeverADefaultDate(string? text)
        {
            Assert.Null(ConversionHelper.ToDateOnlyNull(text, "yyyy-MM-dd"));
        }

        [Fact]
        public void ToDateOnlyNull_NullFormat_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToDateOnlyNull("2095-03-04", null!));
        }

        [Fact]
        public void ToText_CultureWithCommaDecimal_StillUsesDot()
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                Assert.Equal("1.5", ConversionHelper.ToText(1.5d));
                Assert.Equal(1.5d, ConversionHelper.ToDouble("1.5"));
                Assert.Equal("05/12/2024", ConversionHelper.FormatDate(new DateOnly(2024, 12, 5)));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Theory]
        [InlineData("12", 12)]
        [InlineData(" 12 ", 12)]
        [InlineData("-5", -5)]
        [InlineData("32767", 32767)]
        [InlineData("32768", 0)]
        [InlineData("1.5", 0)]
        [InlineData("abc", 0)]
        [InlineData("", 0)]
        [InlineData(null, 0)]
        public void ToInt16_Value_ReturnsNumberOrZero(object? value, int expected)
        {
            Assert.Equal((short)expected, ConversionHelper.ToInt16(value));
        }

        [Theory]
        [InlineData("12", 12)]
        [InlineData("-2147483648", int.MinValue)]
        [InlineData("2147483647", int.MaxValue)]
        [InlineData("2147483648", 0)]
        [InlineData("1,000", 0)]
        [InlineData("abc", 0)]
        [InlineData(null, 0)]
        [InlineData(7, 7)]
        public void ToInt32_Value_ReturnsNumberOrZero(object? value, int expected)
        {
            Assert.Equal(expected, ConversionHelper.ToInt32(value));
        }

        [Theory]
        [InlineData(7, 7)]
        [InlineData(1, 1)]
        [InlineData(0, null)]
        [InlineData(-3, null)]
        public void ToPositiveIdOrNull_Value_ReturnsIdOrNull(int value, int? expected)
        {
            Assert.Equal(expected, ConversionHelper.ToPositiveIdOrNull(value));
        }

        [Theory]
        [InlineData("9223372036854775807", long.MaxValue)]
        [InlineData("2147483648", 2147483648L)]
        [InlineData("-9", -9L)]
        [InlineData("9223372036854775808", 0L)]
        [InlineData("x", 0L)]
        [InlineData(null, 0L)]
        public void ToInt64_Value_ReturnsNumberOrZero(object? value, long expected)
        {
            Assert.Equal(expected, ConversionHelper.ToInt64(value));
        }

        [Theory]
        [InlineData(true, 1)]
        [InlineData(false, 0)]
        public void ToInteger_Flag_ReturnsOneOrZero(bool value, int expected)
        {
            Assert.Equal(expected, ConversionHelper.ToInteger(value));
        }

        [Theory]
        [InlineData("12.5", "12.5")]
        [InlineData("1,234.50", "1234.50")]
        [InlineData("-3", "-3")]
        [InlineData("1e3", "0")]
        [InlineData("abc", "0")]
        [InlineData("", "0")]
        [InlineData(null, "0")]
        public void ToDecimal_Value_ReturnsNumberOrZero(object? value, string expected)
        {
            Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), ConversionHelper.ToDecimal(value));
        }

        [Fact]
        public void ToDecimal_DecimalValue_KeepsTheValue()
        {
            Assert.Equal(2.75m, ConversionHelper.ToDecimal(2.75m));
        }

        [Theory]
        [InlineData("1e3", 1000d)]
        [InlineData("1,234.5", 1234.5d)]
        [InlineData("-0.25", -0.25d)]
        [InlineData("abc", 0d)]
        [InlineData(null, 0d)]
        public void ToDouble_Value_ReturnsNumberOrZero(object? value, double expected)
        {
            Assert.Equal(expected, ConversionHelper.ToDouble(value));
        }

        [Theory]
        [InlineData("2.5", 2.5f)]
        [InlineData("1,000.5", 1000.5f)]
        [InlineData("abc", 0f)]
        [InlineData(null, 0f)]
        public void ToFloat_Value_ReturnsNumberOrZero(object? value, float expected)
        {
            Assert.Equal(expected, ConversionHelper.ToFloat(value));
        }

        [Theory]
        [InlineData("true")]
        [InlineData("TRUE")]
        [InlineData("True")]
        [InlineData(" true ")]
        [InlineData("1")]
        [InlineData(true)]
        [InlineData(1)]
        public void ToBoolean_TrueLikeValue_ReturnsTrue(object value)
        {
            Assert.True(ConversionHelper.ToBoolean(value));
        }

        [Theory]
        [InlineData("false")]
        [InlineData("0")]
        [InlineData("2")]
        [InlineData("yes")]
        [InlineData("")]
        [InlineData(null)]
        [InlineData(false)]
        [InlineData(0)]
        public void ToBoolean_OtherValue_ReturnsFalse(object? value)
        {
            Assert.False(ConversionHelper.ToBoolean(value));
        }

        [Fact]
        public void ToStringF2_NullNumber_ReturnsZeroWithTwoDecimals()
        {
            decimal? value = null;

            Assert.Equal("0.00", ConversionHelper.ToStringF2(value));
        }

        [Fact]
        public void ToStringF2_Decimal_RoundsToTwoDecimals()
        {
            decimal? value = 12.5m;

            Assert.Equal("12.50", ConversionHelper.ToStringF2(value));
        }

        [Fact]
        public void ToStringF2_Integer_AddsTwoDecimals()
        {
            int? value = 3;

            Assert.Equal("3.00", ConversionHelper.ToStringF2(value));
        }

        [Fact]
        public void ToStringF2_Double_UsesDotAndRoundsAwayFromMidpointArtifacts()
        {
            double? value = 1234.567d;

            Assert.Equal("1234.57", ConversionHelper.ToStringF2(value));
        }

        [Fact]
        public void ToDateTime_DateTimeValue_ReturnsItUnchanged()
        {
            var value = new DateTime(2024, 3, 5, 10, 20, 30, DateTimeKind.Utc);

            var result = ConversionHelper.ToDateTime(value);

            Assert.Equal(value, result);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
        }

        [Fact]
        public void ToDateTime_IsoText_ParsesTheDate()
        {
            Assert.Equal(new DateTime(2024, 3, 5), ConversionHelper.ToDateTime("2024-03-05"));
        }

        [Fact]
        public void ToDateTime_SlashText_ParsesAsMonthFirstInvariant()
        {
            Assert.Equal(new DateTime(2024, 3, 5), ConversionHelper.ToDateTime("03/05/2024"));
        }

        [Theory]
        [InlineData("not a date")]
        [InlineData("")]
        [InlineData(null)]
        public void ToDateTime_Unparsable_ReturnsMinValue(object? value)
        {
            Assert.Equal(DateTime.MinValue, ConversionHelper.ToDateTime(value));
        }

        [Fact]
        public void ToDateTimeExact_MatchingFormat_ParsesTheDate()
        {
            Assert.Equal(new DateTime(2024, 12, 25), ConversionHelper.ToDateTime("25/12/2024", "dd/MM/yyyy"));
        }

        [Theory]
        [InlineData("2024-12-25")]
        [InlineData("")]
        [InlineData(null)]
        public void ToDateTimeExact_NotMatchingFormat_ReturnsMinValue(string? value)
        {
            Assert.Equal(DateTime.MinValue, ConversionHelper.ToDateTime(value, "dd/MM/yyyy"));
        }

        [Fact]
        public void ToDateTimeExact_NullFormat_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToDateTime("25/12/2024", null!));
        }

        [Fact]
        public void ToDateTimeNull_Unparsable_ReturnsNull()
        {
            Assert.Null(ConversionHelper.ToDateTimeNull("garbage"));
        }

        [Fact]
        public void ToDateTimeNull_DateTimeValue_ReturnsIt()
        {
            var value = new DateTime(2020, 2, 29, 1, 2, 3, DateTimeKind.Utc);

            Assert.Equal(value, ConversionHelper.ToDateTimeNull(value));
        }

        [Fact]
        public void ToUtcDate_DateWithTime_ReturnsMidnightUtcOfSameDay()
        {
            var value = new DateTime(2024, 5, 6, 13, 45, 59, DateTimeKind.Local);

            var result = ConversionHelper.ToUtcDate(value);

            Assert.Equal(new DateTime(2024, 5, 6, 0, 0, 0, DateTimeKind.Utc), result);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(TimeSpan.Zero, result.TimeOfDay);
        }

        [Fact]
        public void ToUtc_UnspecifiedDatabaseValue_KeepsTheTimeAndMarksItUtc()
        {
            var value = new DateTime(2026, 12, 3, 10, 15, 30, DateTimeKind.Unspecified);

            var result = ConversionHelper.ToUtc(value);

            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(value.Ticks, result.Ticks);
        }

        [Fact]
        public void ToUtc_LocalValue_ConvertsToUtc()
        {
            var value = new DateTime(2026, 12, 3, 10, 15, 30, DateTimeKind.Local);

            var result = ConversionHelper.ToUtc(value);

            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(value.ToUniversalTime(), result);
        }

        [Theory]
        [InlineData(2026, 12, 4, 11, 59, 3)]
        [InlineData(2026, 12, 4, 12, 0, 4)]
        [InlineData(2026, 12, 4, 23, 30, 4)]
        public void EarliestCalendarDate_TwelveHoursBehind_ReturnsThatZonesDate(int year, int month, int day, int hour, int minute, int expectedDay)
        {
            var result = ConversionHelper.EarliestCalendarDate(new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc), 12);

            Assert.Equal(new DateTime(2026, 12, expectedDay, 0, 0, 0, DateTimeKind.Utc), result);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
        }

        [Fact]
        public void FormatDate_Null_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.FormatDate((DateTime?)null));
        }

        [Fact]
        public void FormatIsoDate_WritesYearMonthDayWithNoTime()
        {
            Assert.Equal("2026-12-05", ConversionHelper.FormatIsoDate(new DateTime(2026, 12, 5, 23, 30, 0)));
            Assert.Equal("2024-02-29", ConversionHelper.FormatIsoDate(new DateTime(2024, 2, 29)));
        }

        [Fact]
        public void FormatIsoDate_IgnoresTheCurrentCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
                Assert.Equal("2026-01-09", ConversionHelper.FormatIsoDate(new DateTime(2026, 1, 9)));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void FormatDate_DateTimeWithoutZone_ReturnsDayMonthYear()
        {
            Assert.Equal("05/12/2024", ConversionHelper.FormatDate(new DateTime(2024, 12, 5, 23, 30, 0)));
        }

        [Fact]
        public void FormatDate_UtcValueWithZone_ConvertsToTheZoneFirst()
        {
            var utc = new DateTime(2024, 12, 5, 23, 30, 0, DateTimeKind.Utc);

            Assert.Equal("06/12/2024", ConversionHelper.FormatDate(utc, _plusFiveThirty));
        }

        [Fact]
        public void FormatDate_UnspecifiedKindWithZone_IsTreatedAsUtc()
        {
            var unspecified = new DateTime(2024, 12, 5, 23, 30, 0, DateTimeKind.Unspecified);

            Assert.Equal("06/12/2024", ConversionHelper.FormatDate(unspecified, _plusFiveThirty));
        }

        [Fact]
        public void FormatDate_LocalValueWithZone_ConvertsFromItsUniversalTime()
        {
            var local = new DateTime(2024, 12, 5, 23, 30, 0, DateTimeKind.Local);
            string expected = TimeZoneInfo.ConvertTimeFromUtc(local.ToUniversalTime(), _plusFiveThirty).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            Assert.Equal(expected, ConversionHelper.FormatDate(local, _plusFiveThirty));
        }

        [Fact]
        public void FormatDateOnly_Null_ReturnsEmpty()
        {
            DateOnly? value = null;

            Assert.Equal(string.Empty, ConversionHelper.FormatDate(value));
        }

        [Fact]
        public void FormatDateOnly_Date_ReturnsDayMonthYear()
        {
            DateOnly? value = new DateOnly(2024, 1, 9);

            Assert.Equal("09/01/2024", ConversionHelper.FormatDate(value));
        }

        [Theory]
        [InlineData(14, 5, "02:05 PM")]
        [InlineData(0, 30, "12:30 AM")]
        [InlineData(12, 0, "12:00 PM")]
        public void FormatTime_Time_ReturnsTwelveHourClock(int hour, int minute, string expected)
        {
            TimeOnly? value = new TimeOnly(hour, minute);

            Assert.Equal(expected, ConversionHelper.FormatTime(value));
        }

        [Fact]
        public void FormatTime_Null_ReturnsEmpty()
        {
            TimeOnly? value = null;

            Assert.Equal(string.Empty, ConversionHelper.FormatTime(value));
        }

        [Fact]
        public void FormatDateWithMonth_Date_ReturnsMonthInWords()
        {
            Assert.Equal("05-December 2024", ConversionHelper.FormatDateWithMonth(new DateTime(2024, 12, 5)));
        }

        [Fact]
        public void FormatDateWithMonth_Null_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.FormatDateWithMonth(null));
        }

        [Fact]
        public void FormatDateWithMonth_UtcValueWithZone_ConvertsToTheZoneFirst()
        {
            var utc = new DateTime(2024, 12, 31, 20, 0, 0, DateTimeKind.Utc);

            Assert.Equal("01-January 2025", ConversionHelper.FormatDateWithMonth(utc, _plusFiveThirty));
        }

        [Theory]
        [InlineData(1, "January")]
        [InlineData(12, "December")]
        [InlineData(0, "")]
        [InlineData(13, "")]
        public void FormatMonthName_Number_ReturnsTheEnglishNameOrEmpty(int month, string expected)
        {
            Assert.Equal(expected, ConversionHelper.FormatMonthName(month));
        }

        [Fact]
        public void FormatDateTime_DateTime_ReturnsDateAndTwelveHourTime()
        {
            Assert.Equal("05/12/2024 02:05 PM", ConversionHelper.FormatDateTime(new DateTime(2024, 12, 5, 14, 5, 0)));
        }

        [Fact]
        public void FormatDateTime_Null_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.FormatDateTime(null));
        }

        [Fact]
        public void FormatDateTime_UtcValueWithZone_ConvertsToTheZoneFirst()
        {
            var utc = new DateTime(2024, 12, 5, 20, 0, 0, DateTimeKind.Utc);

            Assert.Equal("06/12/2024 01:30 AM", ConversionHelper.FormatDateTime(utc, _plusFiveThirty));
        }

        [Theory]
        [InlineData(2024, 5, 6, 19)]
        [InlineData(2021, 1, 3, 53)]
        [InlineData(2024, 12, 30, 1)]
        [InlineData(2024, 1, 1, 1)]
        public void GetWeekOfYear_Date_ReturnsIsoWeek(int year, int month, int day, int expected)
        {
            Assert.Equal(expected, ConversionHelper.GetWeekOfYear(new DateTime(year, month, day)));
        }

        [Fact]
        public void FormatAge_BirthDateAfterToday_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.FormatAge(new DateOnly(2025, 1, 2), new DateOnly(2025, 1, 1)));
        }

        [Fact]
        public void FormatAge_SameDay_ReturnsZeros()
        {
            Assert.Equal("0Y 0M 0D", ConversionHelper.FormatAge(new DateOnly(2025, 6, 15), new DateOnly(2025, 6, 15)));
        }

        [Fact]
        public void FormatAge_ThisMonthsDayAlreadyPassed_CountsWholeMonthsAndRemainingDays()
        {
            Assert.Equal("24Y 2M 5D", ConversionHelper.FormatAge(new DateOnly(2000, 1, 15), new DateOnly(2024, 3, 20)));
        }

        [Fact]
        public void FormatAge_MonthDayNotReachedYet_StepsBackOneMonth()
        {
            Assert.Equal("24Y 1M 1D", ConversionHelper.FormatAge(new DateOnly(2000, 1, 31), new DateOnly(2024, 3, 1)));
        }

        [Fact]
        public void FormatAge_LeapDayBirth_CountsTheYearOnFebruaryTwentyEighth()
        {
            Assert.Equal("1Y 0M 0D", ConversionHelper.FormatAge(new DateOnly(2000, 2, 29), new DateOnly(2001, 2, 28)));
        }

        [Fact]
        public void AppendCode_UrlWithoutQuery_AddsQuestionMark()
        {
            Assert.Equal("https://example.org/reset?code=abc", ConversionHelper.AppendCode("https://example.org/reset", "abc"));
        }

        [Fact]
        public void AppendCode_UrlWithQuery_AddsAmpersand()
        {
            Assert.Equal("https://example.org/reset?lang=en&code=abc", ConversionHelper.AppendCode("https://example.org/reset?lang=en", "abc"));
        }

        [Fact]
        public void AppendCode_CodeWithSpecialCharacters_IsUrlEncoded()
        {
            Assert.Equal("https://example.org/x?code=a%20b%26c%2Fd", ConversionHelper.AppendCode("https://example.org/x", "a b&c/d"));
        }

        [Fact]
        public void AppendCode_UrlWithSurroundingSpaces_IsTrimmed()
        {
            Assert.Equal("https://example.org/x?code=1", ConversionHelper.AppendCode("  https://example.org/x  ", "1"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void AppendCode_BlankUrl_ReturnsEmpty(string? address)
        {
            Assert.Equal(string.Empty, ConversionHelper.AppendCode(address!, "abc"));
        }

        [Fact]
        public void AppendCode_NullCode_AddsAnEmptyCode()
        {
            Assert.Equal("https://example.org/x?code=", ConversionHelper.AppendCode("https://example.org/x", null!));
        }
    }
}
