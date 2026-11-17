namespace CatholicConnect.Donor.API.Tests.Validators.Donation
{
    /// <summary>
    /// Tests of the Donation validators: the list filters, the history row, the cheque decision (a reject needs a reason) and the views.
    /// </summary>
    public class DonationValidatorTests
    {
        /// <summary>The default list query is valid.</summary>
        [Fact]
        public void Query_Default_IsValid()
        {
            Assert.True(new DonationQueryDTOValidator().Validate(new DonationQueryDTO()).IsValid);
            Assert.True(new DonationQueryDTOValidator().Validate(new DonationQueryDTO { DonorTypeId = 2, DonatedBy = 17, EventId = 0, EventStatusId = 3 }).IsValid);
        }

        /// <summary>The list filter rules.</summary>
        [Fact]
        public void Query_Rules_FailWithTheirMessages()
        {
            var validator = new DonationQueryDTOValidator();

            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(validator.Validate(new DonationQueryDTO { DonorTypeId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonatedByInvalid, Assert.Single(validator.Validate(new DonationQueryDTO { DonatedBy = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventFilterInvalid, Assert.Single(validator.Validate(new DonationQueryDTO { EventId = -1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.StatusInvalid, Assert.Single(validator.Validate(new DonationQueryDTO { EventStatusId = 5 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DateRangeInvalid, Assert.Single(validator.Validate(new DonationQueryDTO { DateFrom = new DateTime(2026, 2, 1), DateTo = new DateTime(2026, 1, 1) }).Errors).ErrorMessage);
        }

        /// <summary>The history needs the donor, and the group for a group row.</summary>
        [Fact]
        public void History_Rules_FailWithTheirMessages()
        {
            var validator = new DonationHistoryQueryDTOValidator();

            Assert.True(validator.Validate(new DonationHistoryQueryDTO { DonorId = 1273, EventId = 0 }).IsValid);
            Assert.Equal(DonorMessages.DonorRequired, Assert.Single(validator.Validate(new DonationHistoryQueryDTO { DonorId = 0, EventId = 21 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(validator.Validate(new DonationHistoryQueryDTO { DonorTypeId = 2, DonorId = 1389, EventId = 27 }).Errors).ErrorMessage);
        }

        /// <summary>An approve needs no reason; a reject without a reason answers 400.</summary>
        /// <param name="reason">The reason.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Cheque_RejectWithoutReason_FailsWithReasonRequired(string? reason)
        {
            var validator = new ChequeStatusDTOValidator();

            Assert.True(validator.Validate(new ChequeStatusDTO { ChequeId = 5, Approve = true, Reason = reason }).IsValid);
            Assert.Equal(DonorMessages.ReasonRequired, Assert.Single(validator.Validate(new ChequeStatusDTO { ChequeId = 5, Approve = false, Reason = reason }).Errors).ErrorMessage);
        }

        /// <summary>The cheque id and the reason length.</summary>
        [Fact]
        public void Cheque_Rules_FailWithTheirMessages()
        {
            var validator = new ChequeStatusDTOValidator();

            Assert.True(validator.Validate(new ChequeStatusDTO { ChequeId = 5, Approve = false, Reason = "Signature missing" }).IsValid);
            Assert.Equal(DonorMessages.ChequeRequired, Assert.Single(validator.Validate(new ChequeStatusDTO { ChequeId = 0, Approve = true }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReasonTooLong, Assert.Single(validator.Validate(new ChequeStatusDTO { ChequeId = 5, Approve = false, Reason = new string('r', DonationLimits.ReasonMaxLength + 1) }).Errors).ErrorMessage);
        }

        /// <summary>The single donor and group views need their id.</summary>
        [Fact]
        public void Views_NeedTheirId()
        {
            Assert.Equal(DonorMessages.DonorRequired, Assert.Single(new DonorDonationQueryDTOValidator().Validate(new DonorDonationQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(new GroupDonationQueryDTOValidator().Validate(new GroupDonationQueryDTO()).Errors).ErrorMessage);
            Assert.True(new GroupDonationQueryDTOValidator().Validate(new GroupDonationQueryDTO { GroupId = 17 }).IsValid);
        }
    }
}
