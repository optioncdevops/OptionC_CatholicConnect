namespace CatholicConnect.JobPortal.API.Tests.Validators.Hiring
{
    /// <summary>
    /// Tests for the message validators of both sides (PHASE.md D5-8): valid inputs pass, and each rule refuses its own bad value with its catalog message.
    /// </summary>
    public class HiringValidatorsTests
    {
        [Theory]
        [InlineData("Hello", true)]
        [InlineData("Line one\r\nLine\ttwo", true)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("a\u0000b", false)]
        [InlineData("a\u0007b", false)]
        public void Message_PlainTextOneTo2000(string body, bool valid)
        {
            var result = new MessageDTOValidator().Validate(new MessageDTO { ApplicationId = 9, Body = body });

            Assert.Equal(valid, result.IsValid);
            Assert.True(valid || result.Errors.TrueForAll(error => error.ErrorMessage == JobPortalMessages.MessageInvalid));
        }

        [Fact]
        public void Message_LengthAndApplication()
        {
            var validator = new MessageDTOValidator();
            Assert.True(validator.Validate(new MessageDTO { ApplicationId = 9, Body = new string('b', 2000) }).IsValid);
            Assert.Equal(JobPortalMessages.MessageInvalid, Assert.Single(validator.Validate(new MessageDTO { ApplicationId = 9, Body = new string('b', 2001) }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicationIdRequired, Assert.Single(validator.Validate(new MessageDTO { Body = "x" }).Errors).ErrorMessage);
        }

        [Fact]
        public void MessageQuery_PagingAndApplication()
        {
            var validator = new MessageQueryDTOValidator();
            Assert.True(validator.Validate(new MessageQueryDTO { ApplicationId = 9, PageSize = 50 }).IsValid);
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(validator.Validate(new MessageQueryDTO { ApplicationId = 9, PageSize = 51 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new MessageQueryDTO { ApplicationId = 9, PageNumber = 0 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicationIdRequired, Assert.Single(validator.Validate(new MessageQueryDTO()).Errors).ErrorMessage);
        }
    }
}
