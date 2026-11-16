namespace CatholicConnect.Event.API.Tests.Validators.Invitation
{
    /// <summary>
    /// Tests for <see cref="InvitationDTOValidator"/>: the subject, the message, the number of recipients, each address and the duplicates, each rule with its message.
    /// </summary>
    public class InvitationDTOValidatorTests
    {
        private static InvitationDTO Valid()
        {
            return new InvitationDTO { Subject = "Parish Feast", Message = "Please come.", Recipients = ["a@example.org", "b.c+d@mail.example.org"] };
        }

        private static string[] Messages(InvitationDTO input)
        {
            return [.. new InvitationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Invitation_ValidValues_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Subject_Missing_FailsWithSubjectRequired()
        {
            var input = Valid();
            input.Subject = " ";

            Assert.Equal([EventMessages.InvitationSubjectRequired], Messages(input));
        }

        [Fact]
        public void Subject_Of151Characters_FailsWithTooLong()
        {
            var input = Valid();
            input.Subject = new string('s', 151);

            Assert.Equal([EventMessages.InvitationSubjectTooLong], Messages(input));
        }

        [Fact]
        public void Message_Of2001Characters_FailsWithTooLong()
        {
            var input = Valid();
            input.Message = new string('m', 2001);

            Assert.Equal([EventMessages.InvitationMessageTooLong], Messages(input));
        }

        [Fact]
        public void Recipients_None_FailsWithRecipientsRequired()
        {
            var input = Valid();
            input.Recipients = [];

            Assert.Equal([EventMessages.InvitationRecipientsRequired], Messages(input));
        }

        [Fact]
        public void Recipients_51_FailsWithTooMany()
        {
            var input = Valid();
            input.Recipients = [.. Enumerable.Range(1, 51).Select(number => $"r{number}@example.org")];

            Assert.Equal([EventMessages.InvitationRecipientsTooMany], Messages(input));
        }

        [Fact]
        public void Recipients_SameAddressInAnotherCase_FailsWithDuplicate()
        {
            var input = Valid();
            input.Recipients = ["a@example.org", "A@EXAMPLE.ORG"];

            Assert.Equal([EventMessages.InvitationRecipientDuplicate], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        [InlineData("a,b@example.org")]
        [InlineData("a@example")]
        public void Recipient_NotAnAddress_FailsWithRecipientInvalid(string email)
        {
            var input = Valid();
            input.Recipients = [email];

            Assert.Equal([EventMessages.InvitationRecipientInvalid], Messages(input));
        }

        [Fact]
        public void Recipient_Of256Characters_FailsWithRecipientInvalid()
        {
            var input = Valid();
            input.Recipients = [new string('a', 244) + "@example.org"];

            Assert.Equal([EventMessages.InvitationRecipientInvalid], Messages(input));
        }
    }
}
