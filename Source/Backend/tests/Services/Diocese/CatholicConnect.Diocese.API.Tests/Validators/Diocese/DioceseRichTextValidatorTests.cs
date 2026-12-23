namespace CatholicConnect.Diocese.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for the History and Notes limits of <see cref="DioceseDTOValidator"/>: at most 1000 text characters, tags not counted.
    /// </summary>
    public class DioceseRichTextValidatorTests
    {
        /// <summary>
        /// A plain text of the given number of characters.
        /// </summary>
        private static string Text(int length)
        {
            return new string('a', length);
        }

        /// <summary>
        /// A History or Notes of exactly the limit passes, and one character more is refused with its message.
        /// </summary>
        /// <param name="length">The number of text characters.</param>
        /// <param name="accepted">Whether the text is accepted.</param>
        [Theory]
        [InlineData(0, true)]
        [InlineData(1000, true)]
        [InlineData(1001, false)]
        public void Validate_HistoryAndNotes_AllowAtMostTheLimitInTextCharacters(int length, bool accepted)
        {
            var errors = new DioceseDTOValidator().Validate(new DioceseDTO { History = Text(length), Notes = Text(length) }).Errors;

            Assert.Equal(!accepted, errors.Any(error => error.ErrorMessage == DioceseMessages.HistoryTooLong));
            Assert.Equal(!accepted, errors.Any(error => error.ErrorMessage == DioceseMessages.NotesTooLong));
        }

        /// <summary>
        /// The tags of a rich text are not counted: 1000 characters of text inside many tags still pass, and an empty editor (an empty paragraph) passes.
        /// </summary>
        [Fact]
        public void Validate_HistoryAndNotes_DoNotCountTags()
        {
            string tagged = "<p><strong><em>" + Text(1000) + "</em></strong></p>";
            var errors = new DioceseDTOValidator().Validate(new DioceseDTO { History = tagged, Notes = "<p><br></p>" }).Errors;

            Assert.DoesNotContain(errors, error => error.ErrorMessage == DioceseMessages.HistoryTooLong);
            Assert.DoesNotContain(errors, error => error.ErrorMessage == DioceseMessages.NotesTooLong);
        }

        /// <summary>
        /// A missing History or Notes passes.
        /// </summary>
        [Fact]
        public void Validate_MissingHistoryAndNotes_DoNotRaiseTheLimitMessages()
        {
            var errors = new DioceseDTOValidator().Validate(new DioceseDTO { History = null, Notes = null }).Errors;

            Assert.DoesNotContain(errors, error => error.ErrorMessage is DioceseMessages.HistoryTooLong or DioceseMessages.NotesTooLong);
        }
    }
}
