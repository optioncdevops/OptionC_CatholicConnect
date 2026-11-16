namespace CatholicConnect.Parish.API.Tests.Validators.PastorMessage
{
    /// <summary>
    /// Tests for <see cref="PastorMessageDTOValidator"/>: a message is required (white space only counts as missing) and passes at the request bound and fails
    /// one character above it, each failure with its catalog message.
    /// </summary>
    public class PastorMessageValidatorTests
    {
        /// <summary>The messages of a Pastor Message form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PastorMessageDTO input)
        {
            return [.. new PastorMessageDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The validator messages are the catalog texts, in Title Case, and the bound is the request limit.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Message Is Required.", ParishMessages.PastorMessageRequired);
            Assert.Equal("Message Must Be 20000 Characters Or Fewer.", ParishMessages.PastorMessageTooLong);
            Assert.Equal(20000, PastorMessageLimits.MessageMaxLength);
            Assert.Equal(-1, PastorMessageLimits.UnboundedTextSize);
        }

        /// <summary>A message is valid, plain text with line breaks included.</summary>
        [Fact]
        public void Message_Valid_IsValid()
        {
            Assert.Empty(Messages(new PastorMessageDTO { Message = "Peace be with you." }));
            Assert.Empty(Messages(new PastorMessageDTO { Message = "Dear parishioners,\r\nPeace be with you." }));
        }

        /// <summary>A missing message gives the required message only (white space only counts as missing).</summary>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\r\n")]
        public void Message_Missing_GivesTheRequiredMessage(string message)
        {
            Assert.Equal([ParishMessages.PastorMessageRequired], Messages(new PastorMessageDTO { Message = message }));
        }

        /// <summary>A null message gives the required message only.</summary>
        [Fact]
        public void Message_Null_GivesTheRequiredMessage()
        {
            Assert.Equal([ParishMessages.PastorMessageRequired], Messages(new PastorMessageDTO { Message = null! }));
        }

        /// <summary>A message is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Message_Limit_IsTheEdge()
        {
            Assert.Empty(Messages(new PastorMessageDTO { Message = new string('a', PastorMessageLimits.MessageMaxLength) }));
            Assert.Equal([ParishMessages.PastorMessageTooLong], Messages(new PastorMessageDTO { Message = new string('a', PastorMessageLimits.MessageMaxLength + 1) }));
        }

        /// <summary>Rich text with no text left once it is sanitised counts as missing (P67).</summary>
        /// <param name="message">The rich text.</param>
        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert(1)</script>")]
        public void Message_RichTextWithoutText_GivesTheRequiredMessage(string message)
        {
            Assert.Equal([ParishMessages.PastorMessageRequired], Messages(new PastorMessageDTO { Message = message }));
        }

        /// <summary>Formatted rich text is valid (P67).</summary>
        [Fact]
        public void Message_FormattedRichText_IsValid()
        {
            Assert.Empty(Messages(new PastorMessageDTO { Message = "<p>Dear parishioners,</p><p><em>Peace</em> be with you.</p>" }));
        }
    }
}
