namespace CatholicConnect.Event.API.Tests.Validators.Discount
{
    /// <summary>
    /// Tests for <see cref="DiscountDTOValidator"/> and <see cref="PricePreviewQueryDTOValidator"/>: the ticket, the code, the offer types and their fields, the ticket
    /// numbers and range, the validity dates, the usage limit and the preview query, each rule with its message.
    /// </summary>
    public class DiscountValidatorTests
    {
        private static DiscountDTO Percent()
        {
            return new DiscountDTO { TicketId = 4, Code = "EARLY_25", OfferType = 3, Value = 25m, AppliesTo = 1, ValidFrom = "2030-01-01", ValidTo = "2030-01-31", UsageLimit = 10 };
        }

        private static string[] Messages(DiscountDTO input)
        {
            return [.. new DiscountDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void PercentDiscount_ValidValues_IsValid()
        {
            Assert.Empty(Messages(Percent()));
        }

        [Fact]
        public void BuyGetDiscount_ValidValues_IsValidAndTheOtherFieldsAreNotChecked()
        {
            var input = new DiscountDTO { TicketId = 4, Code = "B2G1", OfferType = 1, BuyQuantity = 2, GetQuantity = 1, Value = -5, AppliesTo = 9, TicketNumbers = "x" };

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(2, "1,2,5")]
        [InlineData(3, "1-10")]
        public void AmountDiscount_SpecificNumbersOrRange_IsValid(int appliesTo, string numbers)
        {
            var input = Percent();
            input.OfferType = 2;
            input.Value = 5m;
            input.AppliesTo = appliesTo;
            input.TicketNumbers = numbers;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Ticket_Missing_FailsWithTicketRequired()
        {
            var input = Percent();
            input.TicketId = 0;

            Assert.Equal([EventMessages.DiscountTicketRequired], Messages(input));
        }

        [Theory]
        [InlineData("", EventMessages.DiscountCodeRequired)]
        [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ12345", EventMessages.DiscountCodeTooLong)]
        [InlineData("SAVE 10", EventMessages.DiscountCodeInvalid)]
        public void Code_Invalid_FailsWithItsMessage(string code, string message)
        {
            var input = Percent();
            input.Code = code;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void OfferType_NotOneToThree_Fails(int offer)
        {
            var input = Percent();
            input.OfferType = offer;

            Assert.Equal([EventMessages.DiscountOfferTypeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null, 1)]
        [InlineData(0, 1)]
        [InlineData(2, 100)]
        public void BuyGetDiscount_QuantitiesMissingOrOutOfRange_FailWithBuyGetInvalid(int? buy, int? get)
        {
            var input = new DiscountDTO { TicketId = 4, Code = "B2G1", OfferType = 1, BuyQuantity = buy, GetQuantity = get };

            Assert.Equal([EventMessages.DiscountBuyGetInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("0")]
        [InlineData("1000000")]
        public void AmountDiscount_ValueMissingOrOutOfRange_FailsWithAmountInvalid(string? value)
        {
            var input = Percent();
            input.OfferType = 2;
            input.Value = value is null ? null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal([EventMessages.DiscountAmountInvalid], Messages(input));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("100.01")]
        public void PercentDiscount_ValueOutOfRange_FailsWithPercentInvalid(string value)
        {
            var input = Percent();
            input.Value = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal([EventMessages.DiscountPercentInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(4)]
        public void PercentDiscount_AppliesToMissingOrUnknown_FailsWithAppliesToInvalid(int? appliesTo)
        {
            var input = Percent();
            input.AppliesTo = appliesTo;

            Assert.Equal([EventMessages.DiscountAppliesToInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null, EventMessages.DiscountNumbersInvalid)]
        [InlineData("1, 2", EventMessages.DiscountNumbersInvalid)]
        [InlineData("0,2", EventMessages.DiscountNumbersInvalid)]
        [InlineData("1-3", EventMessages.DiscountNumbersInvalid)]
        [InlineData("1,2,3,4,5,6,7,8,9,10,11,12,13,14", EventMessages.DiscountNumbersTooLong)]
        public void SpecificNumbers_Invalid_FailWithTheirMessage(string? numbers, string message)
        {
            var input = Percent();
            input.AppliesTo = 2;
            input.TicketNumbers = numbers;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("10-1")]
        [InlineData("0-5")]
        [InlineData("1,5")]
        [InlineData(null)]
        public void Range_Invalid_FailsWithRangeInvalid(string? range)
        {
            var input = Percent();
            input.AppliesTo = 3;
            input.TicketNumbers = range;

            Assert.Equal([EventMessages.DiscountRangeInvalid], Messages(input));
        }

        [Fact]
        public void ValidityDates_NotDates_FailEachWithItsMessage()
        {
            var input = Percent();
            input.ValidFrom = "31/01/2030";
            input.ValidTo = "x";

            Assert.Equal([EventMessages.DiscountValidFromInvalid, EventMessages.DiscountValidToInvalid], Messages(input));
        }

        [Fact]
        public void ValidTo_BeforeValidFrom_FailsWithValidToBeforeFrom()
        {
            var input = Percent();
            input.ValidFrom = "2030-02-01";

            Assert.Equal([EventMessages.DiscountValidToBeforeFrom], Messages(input));
        }

        [Fact]
        public void ValidityAndUsageLimit_Empty_AreValid()
        {
            var input = Percent();
            input.ValidFrom = null;
            input.ValidTo = string.Empty;
            input.UsageLimit = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100000)]
        public void UsageLimit_OutOfRange_FailsWithUsageLimitInvalid(int limit)
        {
            var input = Percent();
            input.UsageLimit = limit;

            Assert.Equal([EventMessages.DiscountUsageLimitInvalid], Messages(input));
        }

        [Fact]
        public void PricePreview_ValidValues_IsValid()
        {
            Assert.True(new PricePreviewQueryDTOValidator().Validate(new PricePreviewQueryDTO { EventId = 3, TicketId = 4, Quantity = 100 }).IsValid);
        }

        [Fact]
        public void PricePreview_InvalidValues_FailEachWithItsMessage()
        {
            string[] messages = [.. new PricePreviewQueryDTOValidator().Validate(new PricePreviewQueryDTO { EventId = 0, TicketId = 0, Quantity = 101 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([EventMessages.EventIdRequired, EventMessages.DiscountTicketRequired, EventMessages.PreviewQuantityInvalid], messages);
        }
    }
}
