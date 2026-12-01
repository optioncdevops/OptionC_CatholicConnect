namespace CatholicConnect.Event.API.Tests.Validators.Ticket
{
    /// <summary>
    /// Tests for <see cref="TicketDTOValidator"/>: the ticket type, the price of a paid ticket, the quantity, the description, the sales period texts and order, and
    /// the tickets per order, each rule with its message.
    /// </summary>
    public class TicketDTOValidatorTests
    {
        private static TicketDTO Valid()
        {
            return new TicketDTO { TicketName = "General", IsPaid = true, Price = 25m, Quantity = 60, SalesStartDate = "2030-01-01", SalesStartTime = "09:00", SalesEndDate = "2030-01-10", SalesEndTime = "18:00", MinPerOrder = 1, MaxPerOrder = 10 };
        }

        private static string[] Messages(TicketDTO input)
        {
            return [.. new TicketDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void PaidTicket_ValidValues_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void FreeTicket_NoPriceAndUnlimitedQuantity_IsValid()
        {
            var input = Valid();
            input.IsPaid = false;
            input.Price = null;
            input.Quantity = 0;
            input.MaxPerOrder = 100;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void TicketName_Missing_FailsWithTicketNameRequired(string name)
        {
            var input = Valid();
            input.TicketName = name;

            Assert.Equal([EventMessages.TicketNameRequired], Messages(input));
        }

        [Fact]
        public void TicketName_TooLong_FailsWithTicketNameTooLong()
        {
            var input = Valid();
            input.TicketName = new string('a', 51);

            Assert.Equal([EventMessages.TicketNameTooLong], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("0")]
        [InlineData("1000000")]
        public void PaidTicket_PriceMissingOrOutOfRange_FailsWithPriceInvalid(string? price)
        {
            var input = Valid();
            input.Price = price is null ? null : decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal([EventMessages.TicketPriceInvalid], Messages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(100000)]
        public void Quantity_OutOfRange_FailsWithQuantityInvalid(int quantity)
        {
            var input = Valid();
            input.Quantity = quantity;
            input.MaxPerOrder = 1;

            Assert.Contains(EventMessages.TicketQuantityInvalid, Messages(input));
        }

        [Fact]
        public void Description_Of501Characters_FailsWithTooLong()
        {
            var input = Valid();
            input.Description = new string('d', 501);

            Assert.Equal([EventMessages.TicketDescriptionTooLong], Messages(input));
        }

        [Fact]
        public void SalesDatesAndTimes_NotInTheirFormat_FailEachWithItsMessage()
        {
            var input = Valid();
            input.SalesStartDate = "01/01/2030";
            input.SalesStartTime = "9am";
            input.SalesEndDate = "";
            input.SalesEndTime = "25:00";

            Assert.Equal([EventMessages.TicketSalesStartDateInvalid, EventMessages.TicketSalesStartTimeInvalid, EventMessages.TicketSalesEndDateInvalid, EventMessages.TicketSalesEndTimeInvalid], Messages(input));
        }

        [Fact]
        public void SalesEnd_NotAfterTheStart_FailsWithEndNotAfterStart()
        {
            var input = Valid();
            input.SalesEndDate = "2030-01-01";
            input.SalesEndTime = "09:00";

            Assert.Equal([EventMessages.TicketSalesEndNotAfterStart], Messages(input));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 101)]
        public void PerOrder_OutOfRange_FailsWithPerOrderInvalid(int min, int max)
        {
            var input = Valid();
            input.Quantity = 0;
            input.MinPerOrder = min;
            input.MaxPerOrder = max;

            Assert.Equal([EventMessages.TicketPerOrderInvalid], Messages(input));
        }

        [Fact]
        public void PerOrder_MinimumAboveMaximum_FailsWithMinAboveMax()
        {
            var input = Valid();
            input.MinPerOrder = 5;
            input.MaxPerOrder = 4;

            Assert.Equal([EventMessages.TicketPerOrderMinAboveMax], Messages(input));
        }

        [Fact]
        public void PerOrder_MaximumAboveALimitedQuantity_FailsWithAboveQuantity()
        {
            var input = Valid();
            input.Quantity = 5;
            input.MaxPerOrder = 6;

            Assert.Equal([EventMessages.TicketPerOrderAboveQuantity], Messages(input));
        }
    }
}
