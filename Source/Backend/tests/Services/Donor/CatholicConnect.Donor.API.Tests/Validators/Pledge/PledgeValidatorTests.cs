namespace CatholicConnect.Donor.API.Tests.Validators.Pledge
{
    /// <summary>
    /// Tests of the Admin pledge validators: the list filters, the confirmation query and the confirmation rows (quantity 1 to 9,999, estimate
    /// 0.00 to 99,999,999.99 with two decimals, a receiver, no pledge twice).
    /// </summary>
    public class PledgeValidatorTests
    {
        private static PledgeConfirmDTO Confirm()
        {
            return new PledgeConfirmDTO { EventId = 15, Lines = [new ReceiptLineDTO { CommitmentId = 9, Quantity = 4, EstimatedAmount = 12.50m, ReceivedBy = 1274 }] };
        }

        private static string Error(PledgeConfirmDTO input)
        {
            return Assert.Single(new PledgeConfirmDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>A confirmation row is valid; an estimate of 0 too (legacy).</summary>
        [Fact]
        public void Confirm_ValidRow_IsValid()
        {
            var input = Confirm();
            Assert.True(new PledgeConfirmDTOValidator().Validate(input).IsValid);

            input.Lines[0].EstimatedAmount = 0m;
            Assert.True(new PledgeConfirmDTOValidator().Validate(input).IsValid);
        }

        /// <summary>No row answers the legacy text.</summary>
        [Fact]
        public void Confirm_NoRow_FailsWithReceiptLinesRequired()
        {
            var input = Confirm();
            input.Lines = [];

            Assert.Equal(DonorMessages.ReceiptLinesRequired, Error(input));
        }

        /// <summary>The same pledge twice answers 400.</summary>
        [Fact]
        public void Confirm_SamePledgeTwice_FailsWithReceiptLinesDuplicate()
        {
            var input = Confirm();
            input.Lines.Add(new ReceiptLineDTO { CommitmentId = 9, Quantity = 1, ReceivedBy = 1274 });

            Assert.Equal(DonorMessages.ReceiptLinesDuplicate, Error(input));
        }

        /// <summary>Quantities outside 1 to 9,999 answer 400.</summary>
        /// <param name="quantity">The quantity.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(10000)]
        public void Confirm_QuantityOutOfRange_FailsWithQuantityRange(int quantity)
        {
            var input = Confirm();
            input.Lines[0].Quantity = quantity;

            Assert.Equal(DonorMessages.QuantityRange, Error(input));
        }

        /// <summary>Estimates outside the range or with three decimals answer 400.</summary>
        [Fact]
        public void Confirm_Estimate_IsChecked()
        {
            var input = Confirm();
            input.Lines[0].EstimatedAmount = -1m;
            Assert.Equal(DonorMessages.EstimateRange, Error(input));

            input.Lines[0].EstimatedAmount = 100_000_000m;
            Assert.Equal(DonorMessages.EstimateRange, Error(input));

            input.Lines[0].EstimatedAmount = 1.005m;
            Assert.Equal(DonorMessages.AmountDecimals, Error(input));
        }

        /// <summary>A row without a receiver or a pledge answers 400.</summary>
        [Fact]
        public void Confirm_MissingIds_Fail()
        {
            var input = Confirm();
            input.Lines[0].ReceivedBy = 0;
            Assert.Equal(DonorMessages.ReceivedByRequired, Error(input));

            input = Confirm();
            input.Lines[0].CommitmentId = 0;
            Assert.Equal(DonorMessages.PledgeInvalid, Error(input));

            input = Confirm();
            input.EventId = 0;
            Assert.Equal(DonorMessages.EventRequired, Error(input));
        }

        /// <summary>The list filters: a positive event, donor type 1 or 2.</summary>
        [Fact]
        public void Lists_Filters_AreChecked()
        {
            Assert.True(new PledgeQueryDTOValidator().Validate(new PledgeQueryDTO()).IsValid);
            Assert.Equal(DonorMessages.EventFilterInvalid, Assert.Single(new PledgeQueryDTOValidator().Validate(new PledgeQueryDTO { EventId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(new PledgeQueryDTOValidator().Validate(new PledgeQueryDTO { DonorTypeId = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventFilterInvalid, Assert.Single(new PledgeStatusQueryDTOValidator().Validate(new PledgeStatusQueryDTO { EventId = -1 }).Errors).ErrorMessage);
        }

        /// <summary>The confirmation query needs the donor, the event and a valid donor type.</summary>
        [Fact]
        public void Confirmation_Query_IsChecked()
        {
            var validator = new PledgeConfirmationQueryDTOValidator();

            Assert.True(validator.Validate(new PledgeConfirmationQueryDTO { DonorId = 1273, EventId = 15 }).IsValid);
            Assert.Equal(DonorMessages.DonorRequired, Assert.Single(validator.Validate(new PledgeConfirmationQueryDTO { EventId = 15 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventRequired, Assert.Single(validator.Validate(new PledgeConfirmationQueryDTO { DonorId = 1273 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(validator.Validate(new PledgeConfirmationQueryDTO { DonorId = 1273, EventId = 15, DonorTypeId = 0 }).Errors).ErrorMessage);
        }
    }
}
