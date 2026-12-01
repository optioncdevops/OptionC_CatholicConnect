namespace CatholicConnect.Event.API.Tests.Validators.Sponsor
{
    /// <summary>
    /// Tests for <see cref="SponsorDTOValidator"/>: the name, the two fixed lists and the fields of the chosen donation type, each rule with its message.
    /// </summary>
    public class SponsorDTOValidatorTests
    {
        private static SponsorDTO Amount()
        {
            return new SponsorDTO { Name = "Domino's 2", SponsorshipType = 1, DonationType = 1, Amount = 1500.50m };
        }

        private static SponsorDTO InKind()
        {
            return new SponsorDTO { Name = "Acme", SponsorshipType = 2, DonationType = 2, ItemName = "Chairs", ItemCount = 40 };
        }

        private static string[] Messages(SponsorDTO input)
        {
            return [.. new SponsorDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void AmountSponsor_ValidValues_IsValid()
        {
            Assert.Empty(Messages(Amount()));
        }

        [Fact]
        public void InKindSponsor_ValidValues_IsValid()
        {
            Assert.Empty(Messages(InKind()));
        }

        [Fact]
        public void Name_Missing_FailsWithNameRequired()
        {
            var input = Amount();
            input.Name = " ";

            Assert.Equal([EventMessages.SponsorNameRequired], Messages(input));
        }

        [Fact]
        public void Name_Of101Characters_FailsWithTooLong()
        {
            var input = Amount();
            input.Name = new string('a', 101);

            Assert.Equal([EventMessages.SponsorNameTooLong], Messages(input));
        }

        [Fact]
        public void Name_WithMarkup_FailsWithNameInvalid()
        {
            var input = Amount();
            input.Name = "<script>";

            Assert.Equal([EventMessages.SponsorNameInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void SponsorshipType_NotAPositiveId_Fails(int type)
        {
            var input = Amount();
            input.SponsorshipType = type;

            Assert.Equal([EventMessages.SponsorshipTypeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void DonationType_NotOneOrTwo_Fails(int type)
        {
            var input = Amount();
            input.DonationType = type;

            Assert.Equal([EventMessages.SponsorDonationTypeInvalid], Messages(input));
        }

        [Fact]
        public void AmountSponsor_NoAmount_FailsWithAmountInvalid()
        {
            var input = Amount();
            input.Amount = null;

            Assert.Equal([EventMessages.SponsorAmountInvalid], Messages(input));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("10000000")]
        public void AmountSponsor_AmountOutOfRange_FailsWithAmountInvalid(string amount)
        {
            var input = Amount();
            input.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal([EventMessages.SponsorAmountInvalid], Messages(input));
        }

        [Fact]
        public void AmountSponsor_LargestAmount_IsValid()
        {
            var input = Amount();
            input.Amount = 9999999.99m;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void AmountSponsor_ItemFieldsAreNotChecked()
        {
            var input = Amount();
            input.ItemName = new string('a', 300);
            input.ItemCount = -1;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void InKindSponsor_NoItemName_FailsWithItemNameRequired()
        {
            var input = InKind();
            input.ItemName = null;

            Assert.Equal([EventMessages.SponsorItemNameRequired], Messages(input));
        }

        [Fact]
        public void InKindSponsor_ItemNameOf151Characters_FailsWithTooLong()
        {
            var input = InKind();
            input.ItemName = new string('a', 151);

            Assert.Equal([EventMessages.SponsorItemNameTooLong], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(100000000)]
        public void InKindSponsor_ItemCountMissingOrOutOfRange_FailsWithItemCountInvalid(int? count)
        {
            var input = InKind();
            input.ItemCount = count;

            Assert.Equal([EventMessages.SponsorItemCountInvalid], Messages(input));
        }

        [Fact]
        public void InKindSponsor_AmountIsNotChecked()
        {
            var input = InKind();
            input.Amount = -3;

            Assert.Empty(Messages(input));
        }
    }
}
