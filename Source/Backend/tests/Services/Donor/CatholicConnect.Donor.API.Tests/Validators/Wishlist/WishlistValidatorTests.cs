namespace CatholicConnect.Donor.API.Tests.Validators.Wishlist
{
    /// <summary>
    /// Tests of the My Wishlist validators (the legacy took a "$" / "," delimited GET string, parsed a float and only tested "above 0", defect
    /// 15): the event of an add, the row of a remove, the paging of the list, and the payment: 1 to 50 rows, an event once, every row with its
    /// event, an amount 1.00 to 999,999.99 with two decimals and Donate As 1 or 2 with the group of a group donation.
    /// </summary>
    public class WishlistValidatorTests
    {
        /// <summary>A valid individual payment row.</summary>
        /// <param name="eventId">The event.</param>
        /// <returns>The row.</returns>
        private static WishlistPayLineDTO Line(int eventId = 27)
        {
            return new WishlistPayLineDTO { EventId = eventId, Amount = 100m };
        }

        /// <summary>The only error message of a payment row.</summary>
        /// <param name="line">The row.</param>
        /// <returns>The message.</returns>
        private static string Error(WishlistPayLineDTO line)
        {
            return Assert.Single(new WishlistPayLineDTOValidator().Validate(line).Errors).ErrorMessage;
        }

        /// <summary>The only error message of a payment.</summary>
        /// <param name="input">The payment.</param>
        /// <returns>The message.</returns>
        private static string Error(WishlistPayDTO input)
        {
            return Assert.Single(new WishlistPayDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>An add needs a positive event.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(27, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        public void Add_Event_IsChecked(int eventId, bool valid)
        {
            var result = new WishlistAddDTOValidator().Validate(new WishlistAddDTO { EventId = eventId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.WishlistEventRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>A remove needs a positive wishlist row.</summary>
        /// <param name="wishlistId">The row.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(88, true)]
        [InlineData(0, false)]
        [InlineData(-5, false)]
        public void Remove_Row_IsChecked(int wishlistId, bool valid)
        {
            var result = new WishlistKeyDTOValidator().Validate(new WishlistKeyDTO { WishlistId = wishlistId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.WishlistRowRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>The list query follows PagedQueryDTOValidator: page, page size, search length and sort column.</summary>
        [Fact]
        public void Query_Paging_IsChecked()
        {
            var validator = new WishlistQueryDTOValidator();

            Assert.True(validator.Validate(new WishlistQueryDTO()).IsValid);
            Assert.True(validator.Validate(new WishlistQueryDTO { PageNumber = 3, PageSize = Constant.Paging.MaxPageSize, Search = new string('s', Constant.Paging.MaxSearchLength), SortBy = "EventName" }).IsValid);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new WishlistQueryDTO { PageNumber = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageSizeInvalid, Assert.Single(validator.Validate(new WishlistQueryDTO { PageSize = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageSizeInvalid, Assert.Single(validator.Validate(new WishlistQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(validator.Validate(new WishlistQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(validator.Validate(new WishlistQueryDTO { SortBy = "EventName;DROP" }).Errors).ErrorMessage);
        }

        /// <summary>An individual row, a group row with its group, and the amounts 1.00 and 999,999.99 are valid.</summary>
        [Fact]
        public void Line_ValidInputs_AreValid()
        {
            var validator = new WishlistPayLineDTOValidator();

            Assert.True(validator.Validate(Line()).IsValid);
            Assert.True(validator.Validate(new WishlistPayLineDTO { EventId = 27, Amount = 1.00m }).IsValid);
            Assert.True(validator.Validate(new WishlistPayLineDTO { EventId = 27, Amount = 999_999.99m }).IsValid);
            Assert.True(validator.Validate(new WishlistPayLineDTO { EventId = 27, Amount = 25.50m, DonorTypeId = DonationLimits.DonorTypeGroup, GroupId = 17 }).IsValid);
        }

        /// <summary>A row needs a positive event.</summary>
        /// <param name="eventId">The event.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Line_NoEvent_FailsWithWishlistEventRequired(int eventId)
        {
            Assert.Equal(DonorMessages.WishlistEventRequired, Error(Line(eventId)));
        }

        /// <summary>An amount outside 1.00 to 999,999.99 answers the range message (the legacy accepted any amount above 0).</summary>
        /// <param name="amount">The amount.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(0.99)]
        [InlineData(-10)]
        [InlineData(1_000_000)]
        public void Line_AmountOutOfRange_FailsWithGivingAmountRange(double amount)
        {
            var line = Line();
            line.Amount = (decimal)amount;

            Assert.Equal(DonorMessages.GivingAmountRange, Error(line));
        }

        /// <summary>An amount with three decimals answers the decimals message.</summary>
        [Fact]
        public void Line_AmountThreeDecimals_FailsWithAmountDecimals()
        {
            var line = Line();
            line.Amount = 10.505m;

            Assert.Equal(DonorMessages.AmountDecimals, Error(line));
        }

        /// <summary>Donate As must be 1 or 2.</summary>
        /// <param name="donorType">The donor type.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Line_InvalidDonorType_FailsWithDonorTypeInvalid(int donorType)
        {
            var line = Line();
            line.DonorTypeId = donorType;

            Assert.Equal(DonorMessages.DonorTypeInvalid, Error(line));
        }

        /// <summary>A group row without a positive group answers the group message; an individual row needs none.</summary>
        /// <param name="groupId">The group.</param>
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-3)]
        public void Line_GroupMissingForTypeTwo_FailsWithGroupRequired(int? groupId)
        {
            var line = new WishlistPayLineDTO { EventId = 27, Amount = 10m, DonorTypeId = DonationLimits.DonorTypeGroup, GroupId = groupId };

            Assert.Equal(DonorMessages.GroupRequired, Error(line));
            Assert.True(new WishlistPayLineDTOValidator().Validate(new WishlistPayLineDTO { EventId = 27, Amount = 10m, GroupId = groupId }).IsValid);
        }

        /// <summary>One row and fifty distinct rows are valid.</summary>
        [Fact]
        public void Pay_OneToFiftyRows_AreValid()
        {
            var validator = new WishlistPayDTOValidator();

            Assert.True(validator.Validate(new WishlistPayDTO { Lines = [Line()] }).IsValid);
            Assert.True(validator.Validate(new WishlistPayDTO { Lines = [.. Enumerable.Range(1, WishlistLimits.PayLinesMax).Select(eventId => Line(eventId))] }).IsValid);
        }

        /// <summary>No rows, no list or fifty-one rows answer the range message.</summary>
        [Fact]
        public void Pay_RowCountOutOfRange_FailsWithWishlistLinesRange()
        {
            Assert.Equal(DonorMessages.WishlistLinesRange, Error(new WishlistPayDTO()));
            Assert.Equal(DonorMessages.WishlistLinesRange, Error(new WishlistPayDTO { Lines = null! }));
            Assert.Equal(DonorMessages.WishlistLinesRange, Error(new WishlistPayDTO { Lines = [.. Enumerable.Range(1, WishlistLimits.PayLinesMax + 1).Select(eventId => Line(eventId))] }));
        }

        /// <summary>The same event twice answers the once message.</summary>
        [Fact]
        public void Pay_SameEventTwice_FailsWithWishlistEventTwice()
        {
            Assert.Equal(DonorMessages.WishlistEventTwice, Error(new WishlistPayDTO { Lines = [Line(27), Line(28), Line(27)] }));
        }

        /// <summary>Every row is checked by the row rules, with the row's index in the property name.</summary>
        [Fact]
        public void Pay_InvalidRow_FailsWithTheRowRule()
        {
            var bad = Line(28);
            bad.Amount = 0.99m;

            var error = Assert.Single(new WishlistPayDTOValidator().Validate(new WishlistPayDTO { Lines = [Line(27), bad] }).Errors);

            Assert.Equal(DonorMessages.GivingAmountRange, error.ErrorMessage);
            Assert.Equal("Lines[1].Amount", error.PropertyName);
        }
    }
}
