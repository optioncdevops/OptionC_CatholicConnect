namespace CatholicConnect.Event.API.Tests.Validators.InKindItem
{
    /// <summary>
    /// Tests for <see cref="InKindItemDTOValidator"/>, <see cref="InKindGiftDTOValidator"/> and <see cref="InKindGiftQueryDTOValidator"/> (decisions P8-6 and P8-8): each
    /// rule with a valid value and each failing value with its message.
    /// </summary>
    public class InKindItemValidatorsTests
    {
        private static InKindItemDTO ValidItem()
        {
            return new InKindItemDTO { Name = "Folding Chairs", RequiredQuantity = 50 };
        }

        private static InKindGiftDTO ValidGift()
        {
            return new InKindGiftDTO { DonorName = "Ann Lee", DonorRole = "Parishioner", Quantity = 10, GiftDate = "2026-11-01" };
        }

        private static string[] Messages(InKindItemDTO input)
        {
            return [.. new InKindItemDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(InKindGiftDTO input)
        {
            return [.. new InKindGiftDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(InKindGiftQueryDTO input)
        {
            return [.. new InKindGiftQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Item_Valid_HasNoError()
        {
            Assert.Empty(Messages(ValidItem()));
        }

        [Fact]
        public void Item_NameMissing_FailsWithNameRequired()
        {
            var input = ValidItem();
            input.Name = "  ";

            Assert.Equal([EventMessages.InKindItemNameRequired], Messages(input));
        }

        [Fact]
        public void Item_NameOf51_FailsWithNameRequired()
        {
            var input = ValidItem();
            input.Name = new string('n', InKindLimits.ItemNameMaxLength + 1);

            Assert.Equal([EventMessages.InKindItemNameRequired], Messages(input));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(99999)]
        public void Item_RequiredQuantityInRange_IsValid(int quantity)
        {
            var input = ValidItem();
            input.RequiredQuantity = quantity;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(100000)]
        public void Item_RequiredQuantityOutOfRange_FailsWithQuantityInvalid(int quantity)
        {
            var input = ValidItem();
            input.RequiredQuantity = quantity;

            Assert.Equal([EventMessages.InKindRequiredQuantityInvalid], Messages(input));
        }

        [Fact]
        public void Gift_Valid_HasNoError()
        {
            Assert.Empty(Messages(ValidGift()));
        }

        [Fact]
        public void Gift_RoleMissing_IsValid()
        {
            var input = ValidGift();
            input.DonorRole = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Gift_DonorMissing_FailsWithDonorRequired()
        {
            var input = ValidGift();
            input.DonorName = string.Empty;

            Assert.Equal([EventMessages.InKindGiftDonorRequired], Messages(input));
        }

        [Fact]
        public void Gift_DonorOf101_FailsWithDonorRequired()
        {
            var input = ValidGift();
            input.DonorName = new string('d', InKindLimits.DonorNameMaxLength + 1);

            Assert.Equal([EventMessages.InKindGiftDonorRequired], Messages(input));
        }

        [Fact]
        public void Gift_RoleOf51_FailsWithRoleTooLong()
        {
            var input = ValidGift();
            input.DonorRole = new string('r', InKindLimits.DonorRoleMaxLength + 1);

            Assert.Equal([EventMessages.InKindGiftRoleTooLong], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(100000)]
        public void Gift_QuantityOutOfRange_FailsWithQuantityInvalid(int quantity)
        {
            var input = ValidGift();
            input.Quantity = quantity;

            Assert.Equal([EventMessages.InKindGiftQuantityInvalid], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("11/01/2026")]
        [InlineData("2026-02-30")]
        public void Gift_DateNotAnIsoDate_FailsWithDateInvalid(string date)
        {
            var input = ValidGift();
            input.GiftDate = date;

            Assert.Equal([EventMessages.InKindGiftDateInvalid], Messages(input));
        }

        [Fact]
        public void GiftQuery_Valid_HasNoError()
        {
            Assert.Empty(Messages(new InKindGiftQueryDTO { EventId = 3, ItemId = 4 }));
        }

        [Fact]
        public void GiftQuery_ItemMissing_FailsWithItemRequired()
        {
            Assert.Equal([EventMessages.InKindItemIdRequired], Messages(new InKindGiftQueryDTO { EventId = 3, ItemId = 0 }));
        }

        [Fact]
        public void GiftQuery_EventMissing_FailsWithEventRequired()
        {
            Assert.Equal([EventMessages.EventIdRequired], Messages(new InKindGiftQueryDTO { EventId = 0, ItemId = 4 }));
        }
    }
}
