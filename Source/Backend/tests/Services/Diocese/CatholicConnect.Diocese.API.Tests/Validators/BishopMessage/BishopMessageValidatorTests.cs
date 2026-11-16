namespace CatholicConnect.Diocese.API.Tests.Validators.BishopMessage
{
    /// <summary>
    /// Tests for <see cref="BishopMessageDTOValidator"/>: the message is required and within the limit of Diocese.BishopMessage.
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
            Assert.Empty(Messages(new BishopMessageDTO { Message = "Peace be with you." }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Message_Empty_FailsWithMessageRequired(string message)
        {
            Assert.Equal([DioceseMessages.BishopMessageRequired], Messages(new BishopMessageDTO { Message = message }));
        }

        [Fact]
        public void Message_AtTheLimit_PassesAndOneOverFails()
        {
            Assert.Empty(Messages(new BishopMessageDTO { Message = new string('m', BishopMessageLimits.MessageMaxLength) }));
            Assert.Equal([DioceseMessages.BishopMessageTooLong], Messages(new BishopMessageDTO { Message = new string('m', BishopMessageLimits.MessageMaxLength + 1) }));
        }
    }
}
