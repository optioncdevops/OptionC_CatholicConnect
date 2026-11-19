namespace CatholicConnect.Event.API.Tests.Validators.PublicEvent
{
    /// <summary>
    /// Tests for <see cref="PledgeDTOValidator"/>, the validator of the anonymous Donate Now body (script 141): each rule with a valid value and each failing value with its
    /// message, including the values an attacker would send (markup in a name or message, an oversized text, a bad address, an amount out of range or with extra decimals).
    /// </summary>
    public class PledgeDTOValidatorTests
    {
        private static PledgeDTO Valid()
        {
            return new PledgeDTO { EventId = 5, FirstName = "Ann", LastName = "O'Neil-Smith Jr.", Email = "ann.test@example.com", Amount = 25.50m, Message = "God bless this event" };
        }

        private static string[] Messages(PledgeDTO input)
        {
            return [.. new PledgeDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Pledge_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Pledge_NoMessage_IsValid()
        {
            var input = Valid();
            input.Message = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Pledge_EventMissing_FailsWithEventRequired()
        {
            var input = Valid();
            input.EventId = 0;

            Assert.Equal([EventMessages.PledgeEventRequired], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("Ann1")]
        [InlineData("Ann@Home")]
        public void Pledge_FirstNameInvalid_FailsWithFirstNameInvalid(string value)
        {
            var input = Valid();
            input.FirstName = value;

            Assert.Equal([EventMessages.PledgeFirstNameInvalid], Messages(input));
        }

        [Fact]
        public void Pledge_FirstNameOf50_IsValidAndOf51Fails()
        {
            var input = Valid();
            input.FirstName = new string('a', PledgeLimits.NameMaxLength);
            Assert.Empty(Messages(input));

            input.FirstName = new string('a', PledgeLimits.NameMaxLength + 1);
            Assert.Equal([EventMessages.PledgeFirstNameInvalid], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("<b>x</b>")]
        [InlineData("Test;DROP TABLE")]
        public void Pledge_LastNameInvalid_FailsWithLastNameInvalid(string value)
        {
            var input = Valid();
            input.LastName = value;

            Assert.Equal([EventMessages.PledgeLastNameInvalid], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-address")]
        [InlineData("a@b")]
        [InlineData("a b@example.com")]
        [InlineData("a@example.com,b@example.com")]
        public void Pledge_EmailInvalid_FailsWithEmailInvalid(string value)
        {
            var input = Valid();
            input.Email = value;

            Assert.Equal([EventMessages.PledgeEmailInvalid], Messages(input));
        }

        [Fact]
        public void Pledge_EmailLongerThan255_Fails()
        {
            var input = Valid();
            input.Email = new string('a', PledgeLimits.EmailMaxLength) + "@example.com";

            Assert.Equal([EventMessages.PledgeEmailInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0.99)]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(100000000)]
        [InlineData(10.123)]
        public void Pledge_AmountInvalid_FailsWithAmountInvalid(double value)
        {
            var input = Valid();
            input.Amount = (decimal)value;

            Assert.Equal([EventMessages.PledgeAmountInvalid], Messages(input));
        }

        [Theory]
        [InlineData(1.00)]
        [InlineData(99999999.99)]
        public void Pledge_AmountOnTheLimits_IsValid(double value)
        {
            var input = Valid();
            input.Amount = (decimal)value;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("<img src=x onerror=alert(1)>")]
        [InlineData("a > b")]
        public void Pledge_MessageWithAngleBrackets_FailsWithMessageInvalid(string value)
        {
            var input = Valid();
            input.Message = value;

            Assert.Equal([EventMessages.PledgeMessageInvalid], Messages(input));
        }

        [Fact]
        public void Pledge_MessageOf500_IsValidAndOf501Fails()
        {
            var input = Valid();
            input.Message = new string('m', PledgeLimits.MessageMaxLength);
            Assert.Empty(Messages(input));

            input.Message = new string('m', PledgeLimits.MessageMaxLength + 1);
            Assert.Equal([EventMessages.PledgeMessageInvalid], Messages(input));
        }

        [Fact]
        public void Limits_EqualTheColumnsAndTheOrganiserForm()
        {
            Assert.Equal(50, PledgeLimits.NameMaxLength);
            Assert.Equal(255, PledgeLimits.EmailMaxLength);
            Assert.Equal(500, PledgeLimits.MessageMaxLength);
            Assert.Equal(DonationLimits.AmountMax, PledgeLimits.AmountMax);
            Assert.Equal(1.00m, PledgeLimits.AmountMin);
        }
    }
}
