namespace CatholicConnect.Donor.API.Tests.Validators.InHand
{
    /// <summary>
    /// Tests of InHandCreateDTOValidator: the donor, purpose, money, quantity and cheque rules on the server (legacy defect 27).
    /// </summary>
    public class InHandValidatorTests
    {
        private static InHandCreateDTO Cash()
        {
            return new InHandCreateDTO { DonorTypeId = 1, DonorId = 1396, EventId = 27, DonationTypeId = 1, Amount = 10.50m };
        }

        private static string Error(InHandCreateDTO input)
        {
            return Assert.Single(new InHandCreateDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>A cash donation of an existing donor to an event is valid.</summary>
        [Fact]
        public void Cash_ExistingDonor_IsValid()
        {
            Assert.True(new InHandCreateDTOValidator().Validate(Cash()).IsValid);
        }

        /// <summary>Amounts outside 1.00 to 99,999,999.99 answer 400.</summary>
        /// <param name="amount">The amount.</param>
        [Theory]
        [InlineData("0.99")]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("100000000.00")]
        public void Cash_AmountOutOfRange_FailsWithAmountRange(string amount)
        {
            var input = Cash();
            input.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(DonorMessages.AmountRange, Error(input));
        }

        /// <summary>The limits themselves are valid.</summary>
        /// <param name="amount">The amount.</param>
        [Theory]
        [InlineData("1.00")]
        [InlineData("99999999.99")]
        public void Cash_AmountAtTheLimits_IsValid(string amount)
        {
            var input = Cash();
            input.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.True(new InHandCreateDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A third decimal answers 400.</summary>
        [Fact]
        public void Cash_ThreeDecimals_FailsWithAmountDecimals()
        {
            var input = Cash();
            input.Amount = 10.505m;

            Assert.Equal(DonorMessages.AmountDecimals, Error(input));
        }

        /// <summary>A missing amount answers 400.</summary>
        [Fact]
        public void Cash_NoAmount_FailsWithAmountRange()
        {
            var input = Cash();
            input.Amount = null;

            Assert.Equal(DonorMessages.AmountRange, Error(input));
        }

        /// <summary>The donor and group rules of an existing donor.</summary>
        [Fact]
        public void ExistingDonor_Rules_FailWithTheirMessages()
        {
            var noDonor = Cash();
            noDonor.DonorId = null;
            var badType = Cash();
            badType.DonorTypeId = 3;
            var noGroup = Cash();
            noGroup.DonorTypeId = 2;

            Assert.Equal(DonorMessages.DonorRequired, Error(noDonor));
            Assert.Equal(DonorMessages.DonorTypeInvalid, Error(badType));
            Assert.Equal(DonorMessages.GroupRequired, Error(noGroup));
        }

        /// <summary>A new donor needs names, a valid e-mail and a 10-digit phone; the existing-donor fields are not checked.</summary>
        [Fact]
        public void NewDonor_Rules_FailWithTheirMessages()
        {
            static InHandCreateDTO New(Action<InHandCreateDTO> change)
            {
                var input = new InHandCreateDTO { IsNewDonor = true, FirstName = "Fiona", LastName = "Fictional", Email = "fiona@e2e.catholicconnect.local", PhoneNumber = "5551234567", EventId = 27, DonationTypeId = 1, Amount = 5m };
                change(input);
                return input;
            }

            Assert.True(new InHandCreateDTOValidator().Validate(New(_ => { })).IsValid);
            Assert.Equal(DonorMessages.FirstNameRequired, Error(New(input => input.FirstName = " ")));
            Assert.Equal(DonorMessages.LastNameTooLong, Error(New(input => input.LastName = new string('a', 51))));
            Assert.Equal(DonorMessages.EmailInvalid, Error(New(input => input.Email = "not-an-email")));
            Assert.Equal(DonorMessages.EmailInvalid, Error(New(input => input.Email = "fiona@example")));
            Assert.Equal(DonorMessages.FirstNameNoDigits, Error(New(input => input.FirstName = "Fiona1")));
            Assert.Equal(DonorMessages.LastNameNoDigits, Error(New(input => input.LastName = "Fic7tional")));
            Assert.True(new InHandCreateDTOValidator().Validate(New(input => input.LastName = "O'Neil-Smith")).IsValid);
            Assert.Equal(DonorMessages.PhoneNumberInvalid, Error(New(input => input.PhoneNumber = "55512")));
        }

        /// <summary>An event donation needs the event, an organisation donation the category (the global one is -1).</summary>
        [Fact]
        public void Purpose_Rules_FailWithTheirMessages()
        {
            var noEvent = Cash();
            noEvent.EventId = null;
            var noCategory = Cash();
            noCategory.IsOrgDonation = true;
            var global = Cash();
            global.IsOrgDonation = true;
            global.CategoryId = -1;

            Assert.Equal(DonorMessages.EventRequired, Error(noEvent));
            Assert.Equal(DonorMessages.CategoryRequired, Error(noCategory));
            Assert.True(new InHandCreateDTOValidator().Validate(global).IsValid);
        }

        /// <summary>The cheque rules: digits, lengths, a date not before today.</summary>
        [Fact]
        public void Cheque_Rules_FailWithTheirMessages()
        {
            static InHandCreateDTO Cheque(Action<InHandCreateDTO> change)
            {
                var input = Cash();
                input.DonationTypeId = 3;
                input.ChequeNumber = "12345";
                input.AccountNumber = "12345678901234567";
                input.ChequeDate = DateTime.Today;
                change(input);
                return input;
            }

            Assert.True(new InHandCreateDTOValidator().Validate(Cheque(_ => { })).IsValid);
            Assert.Equal(DonorMessages.ChequeNumberInvalid, Error(Cheque(input => input.ChequeNumber = "12A45")));
            Assert.Equal(DonorMessages.ChequeNumberInvalid, Error(Cheque(input => input.ChequeNumber = new string('1', 21))));
            Assert.Equal(DonorMessages.AccountNumberInvalid, Error(Cheque(input => input.AccountNumber = new string('1', 18))));
            Assert.Equal(DonorMessages.ChequeDateRequired, Error(Cheque(input => input.ChequeDate = null)));
            Assert.Equal(DonorMessages.ChequeDateInPast, Error(Cheque(input => input.ChequeDate = DateTime.Today.AddDays(-1))));
        }

        /// <summary>A free-text gift: type, quantity 1 to 9,999, an estimate that may be 0.</summary>
        [Fact]
        public void FreeTextGift_Rules_FailWithTheirMessages()
        {
            static InHandCreateDTO Gift(Action<InHandCreateDTO> change)
            {
                var input = Cash();
                input.DonationTypeId = 2;
                input.GiftType = "Blankets";
                input.GiftQuantity = 3;
                input.Amount = 0m;
                change(input);
                return input;
            }

            Assert.True(new InHandCreateDTOValidator().Validate(Gift(_ => { })).IsValid);
            Assert.Equal(DonorMessages.GiftTypeRequired, Error(Gift(input => input.GiftType = "")));
            Assert.Equal(DonorMessages.QuantityRange, Error(Gift(input => input.GiftQuantity = 0)));
            Assert.Equal(DonorMessages.QuantityRange, Error(Gift(input => input.GiftQuantity = 10_000)));
            Assert.Equal(DonorMessages.EstimateRange, Error(Gift(input => input.Amount = -0.01m)));
        }

        /// <summary>Item lines: quantity 1 to 9,999, an estimate from 0, an item once, a positive item id.</summary>
        [Fact]
        public void InKindLines_Rules_FailWithTheirMessages()
        {
            static InHandCreateDTO Gift(params InKindLineDTO[] lines)
            {
                var input = Cash();
                input.DonationTypeId = 2;
                input.Amount = null;
                input.Lines = [.. lines];
                return input;
            }

            Assert.True(new InHandCreateDTOValidator().Validate(Gift(new InKindLineDTO { ItemId = 32, Quantity = 1, EstimatedAmount = 0m })).IsValid);
            Assert.Equal(DonorMessages.QuantityRange, Error(Gift(new InKindLineDTO { ItemId = 32, Quantity = 0, EstimatedAmount = 1m })));
            Assert.Equal(DonorMessages.QuantityRange, Error(Gift(new InKindLineDTO { ItemId = 32, Quantity = 10_000, EstimatedAmount = 1m })));
            Assert.Equal(DonorMessages.EstimateRange, Error(Gift(new InKindLineDTO { ItemId = 32, Quantity = 1, EstimatedAmount = 100_000_000m })));
            Assert.Equal(DonorMessages.ItemInvalid, Error(Gift(new InKindLineDTO { ItemId = 0, Quantity = 1, EstimatedAmount = 1m })));
            Assert.Equal(DonorMessages.InKindLinesDuplicate, Error(Gift(new InKindLineDTO { ItemId = 32, Quantity = 1, EstimatedAmount = 1m }, new InKindLineDTO { ItemId = 32, Quantity = 2, EstimatedAmount = 1m })));
        }

        /// <summary>The description is at most 500.</summary>
        [Fact]
        public void Description_TooLong_FailsWithItsMessage()
        {
            var input = Cash();
            input.Description = new string('d', DonationLimits.DescriptionMaxLength + 1);

            Assert.Equal(DonorMessages.InHandDescriptionTooLong, Error(input));
        }
    }
}
