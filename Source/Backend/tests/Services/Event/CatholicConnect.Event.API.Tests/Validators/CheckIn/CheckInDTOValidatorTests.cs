namespace CatholicConnect.Event.API.Tests.Validators.CheckIn
{
    /// <summary>
    /// Tests for <see cref="CheckInDTOValidator"/>: the scanned or typed attendee code is 1 to 12 letters or digits after trimming, in any letter case.
    /// </summary>
    public class CheckInDTOValidatorTests
    {
        private static string[] Messages(string code)
        {
            return [.. new CheckInDTOValidator().Validate(new CheckInDTO { AttendeeCode = code }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("ATK3M9Q2W7XD")]
        [InlineData("atk3m9q2w7xd")]
        [InlineData(" ATK3M9Q2W7XD ")]
        [InlineData("A")]
        public void Code_LettersAndDigits_IsValid(string code)
        {
            Assert.Empty(Messages(code));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Code_Blank_FailsWithCodeRequired(string code)
        {
            Assert.Equal([EventMessages.AttendeeCodeRequired], Messages(code));
        }

        [Theory]
        [InlineData("ATK3M9Q2W7XD1")]
        [InlineData("AT-123")]
        [InlineData("AT 123")]
        [InlineData("AT'--")]
        public void Code_TooLongOrNotAlphanumeric_FailsWithCodeInvalid(string code)
        {
            Assert.Equal([EventMessages.AttendeeCodeInvalid], Messages(code));
        }
    }
}
