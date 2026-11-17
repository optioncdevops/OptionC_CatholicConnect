namespace CatholicConnect.Event.API.Tests.Validators.Donation
{
    /// <summary>
    /// Tests for <see cref="DonationDTOValidator"/> (decision P8-4): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class DonationDTOValidatorTests
    {
        private static DonationDTO Valid()
        {
            return new DonationDTO { Name = "Mary Jones", PaymentTypeId = 5, Amount = 25.50m, DonationDate = "2026-11-01" };
        }

        private static string[] Messages(DonationDTO input)
        {
            return [.. new DonationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Donation_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Donation_NameMissing_FailsWithNameRequired()
        {
            var input = Valid();
            input.Name = string.Empty;

            Assert.Equal([EventMessages.DonationNameRequired], Messages(input));
        }

        [Fact]
        public void Donation_NameOf100_IsValid()
        {
            var input = Valid();
            input.Name = new string('n', DonationLimits.NameMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Donation_NameOf101_FailsWithNameRequired()
        {
            var input = Valid();
            input.Name = new string('n', DonationLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.DonationNameRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Donation_PaymentTypeNotChosen_FailsWithPaymentTypeRequired(int paymentTypeId)
        {
            var input = Valid();
            input.PaymentTypeId = paymentTypeId;

            Assert.Equal([EventMessages.DonationPaymentTypeRequired], Messages(input));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("0.009")]
        [InlineData("-1")]
        [InlineData("100000000")]
        [InlineData("12.345")]
        public void Donation_AmountOutOfRangeOrTooPrecise_FailsWithAmountInvalid(string amount)
        {
            var input = Valid();
            input.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal([EventMessages.DonationAmountInvalid], Messages(input));
        }

        [Theory]
        [InlineData("0.01")]
        [InlineData("99999999.99")]
        [InlineData("1250")]
        public void Donation_AmountInRange_IsValid(string amount)
        {
            var input = Valid();
            input.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("11/01/2026")]
        [InlineData("2026-13-01")]
        [InlineData("not a date")]
        public void Donation_DateNotAnIsoDate_FailsWithDateInvalid(string date)
        {
            var input = Valid();
            input.DonationDate = date;

            Assert.Equal([EventMessages.DonationDateInvalid], Messages(input));
        }
    }
}
