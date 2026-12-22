namespace CatholicConnect.Diocese.API.Tests.Validators.BishopMessage
{
    /// <summary>
    /// Tests for <see cref="BishopMessageDTOValidator"/>: the message (rich text HTML) is required, must keep some text once sanitised, and is within the limit
    /// of Diocese.BishopMessage.
    /// </summary>
    public class BishopMessageValidatorTests
    {
        private static string[] Messages(BishopMessageDTO input)
        {
            return [.. new BishopMessageDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "Peace be with you." }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Message_Empty_FailsWithMessageRequired(string message)
        {
            Assert.Equal([DioceseMessages.BishopMessageRequired], Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = message }));
        }

        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("<p> </p><p><br></p>")]
        public void Message_HtmlWithNoText_FailsWithMessageRequired(string message)
        {
            Assert.Equal([DioceseMessages.BishopMessageRequired], Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = message }));
        }

        [Fact]
        public void Message_HtmlWithinTheLimit_Passes()
        {
            string html = "<p>" + new string('m', 997) + string.Concat(Enumerable.Repeat("<br>", 4749)) + "</p>";

            Assert.Equal(BishopMessageLimits.MessageMaxLength, html.Length);
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = html }));
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>Peace <strong>be</strong> with <a href=\"https://example.org\">you</a>.</p>" }));
        }

        [Fact]
        public void Message_AboveTheFourThousandCharactersOfTheOldColumn_Passes()
        {
            Assert.True(BishopMessageLimits.MessageMaxLength > 4000);
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>" + new string('m', 1000) + string.Concat(Enumerable.Repeat("<br>", 1250)) + "</p>" }));
        }

        [Fact]
        public void Message_AtTheLimit_PassesAndOneOverFails()
        {
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>" + new string('m', 997) + string.Concat(Enumerable.Repeat("<br>", 4749)) + "</p>" }));
            Assert.Equal([DioceseMessages.BishopMessageTooLong], Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>" + new string('m', 998) + string.Concat(Enumerable.Repeat("<br>", 4749)) + "</p>" }));
        }

        [Fact]
        public void Message_TextLength_AtTheLimitPassesAndOneOverFails()
        {
            Assert.Empty(Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>" + new string('m', BishopMessageLimits.MessageTextMaxLength) + "</p>" }));
            Assert.Equal([DioceseMessages.BishopMessageTextTooLong], Messages(new BishopMessageDTO { ExpectedVersionNo = 0, Message = "<p>" + new string('m', BishopMessageLimits.MessageTextMaxLength + 1) + "</p>" }));
        }
    }
}
