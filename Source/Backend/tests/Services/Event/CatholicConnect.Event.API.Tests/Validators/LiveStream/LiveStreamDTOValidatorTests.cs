namespace CatholicConnect.Event.API.Tests.Validators.LiveStream
{
    /// <summary>
    /// Tests for <see cref="LiveStreamDTOValidator"/> (decision P7-10): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class LiveStreamDTOValidatorTests
    {
        private static LiveStreamDTO Valid()
        {
            return new LiveStreamDTO { Title = "Mass", Description = "Sunday Mass", JoinUrl = "https://meet.example.com/abc?pwd=1", MeetingId = "123 456", Passcode = "x1", StartDate = "2026-12-01", StartTime = "10:00", EndDate = "2026-12-01", EndTime = "11:30" };
        }

        private static string[] Messages(LiveStreamDTO input)
        {
            return [.. new LiveStreamDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Stream_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Stream_TitleMissing_FailsWithTitleRequired()
        {
            var input = Valid();
            input.Title = string.Empty;

            Assert.Equal([EventMessages.LiveStreamTitleRequired], Messages(input));
        }

        [Fact]
        public void Stream_DescriptionOf501_FailsWithDescriptionTooLong()
        {
            var input = Valid();
            input.Description = new string('d', LiveStreamLimits.DescriptionMaxLength + 1);

            Assert.Equal([EventMessages.LiveStreamDescriptionTooLong], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("http://meet.example.com/abc")]
        [InlineData("meet.example.com/abc")]
        [InlineData("javascript:alert(1)")]
        public void Stream_JoinUrlNotHttps_FailsWithJoinUrlInvalid(string url)
        {
            var input = Valid();
            input.JoinUrl = url;

            Assert.Equal([EventMessages.LiveStreamJoinUrlInvalid], Messages(input));
        }

        [Fact]
        public void Stream_JoinUrlOf501_FailsWithJoinUrlInvalid()
        {
            var input = Valid();
            input.JoinUrl = "https://meet.example.com/" + new string('a', LiveStreamLimits.JoinUrlMaxLength);

            Assert.Equal([EventMessages.LiveStreamJoinUrlInvalid], Messages(input));
        }

        [Fact]
        public void Stream_PasscodeOf51_FailsWithMeetingTooLong()
        {
            var input = Valid();
            input.Passcode = new string('p', LiveStreamLimits.PasscodeMaxLength + 1);

            Assert.Equal([EventMessages.LiveStreamMeetingTooLong], Messages(input));
        }

        [Fact]
        public void Stream_StartTimeNotATime_FailsWithTimesInvalid()
        {
            var input = Valid();
            input.StartTime = "25:00";

            Assert.Equal([EventMessages.LiveStreamTimesInvalid], Messages(input));
        }

        [Theory]
        [InlineData("10:00")]
        [InlineData("09:59")]
        public void Stream_EndNotAfterStart_FailsWithTimesInvalid(string endTime)
        {
            var input = Valid();
            input.EndTime = endTime;

            Assert.Equal([EventMessages.LiveStreamTimesInvalid], Messages(input));
        }

        [Fact]
        public void Stream_EndOnTheNextDay_IsValid()
        {
            var input = Valid();
            input.EndDate = "2026-12-02";
            input.EndTime = "08:00";

            Assert.Empty(Messages(input));
        }
    }
}
