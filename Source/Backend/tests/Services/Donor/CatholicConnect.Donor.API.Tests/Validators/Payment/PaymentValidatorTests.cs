namespace CatholicConnect.Donor.API.Tests.Validators.Payment
{
    /// <summary>
    /// Tests of the callback validator (the legacy api/UpdatePaymentStatus accepted any status): the reference required and at most 100
    /// characters, only the statuses a provider may send, the reason at most 250 characters.
    /// </summary>
    public class PaymentValidatorTests
    {
        /// <summary>A Funded and a Rejected callback with a reason are valid.</summary>
        [Fact]
        public void Callback_Valid_IsValid()
        {
            var validator = new PaymentCallbackDTOValidator();

            Assert.True(validator.Validate(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 3 }).IsValid);
            Assert.True(validator.Validate(new PaymentCallbackDTO { ProviderReference = new string('r', PaymentLimits.ProviderReferenceMaxLength), PaymentStatusId = 2, FailedReason = new string('x', PaymentLimits.FailedReasonMaxLength) }).IsValid);
        }

        /// <summary>A missing or too long reference answers 400 with its message.</summary>
        [Fact]
        public void Callback_Reference_IsRequiredAndLimited()
        {
            var validator = new PaymentCallbackDTOValidator();

            Assert.Equal(DonorMessages.ProviderReferenceRequired, Assert.Single(validator.Validate(new PaymentCallbackDTO { PaymentStatusId = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ProviderReferenceTooLong, Assert.Single(validator.Validate(new PaymentCallbackDTO { ProviderReference = new string('r', PaymentLimits.ProviderReferenceMaxLength + 1), PaymentStatusId = 3 }).Errors).ErrorMessage);
        }

        /// <summary>Cancelled (stopped by the donor), Pending and unknown codes cannot come from a provider.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [InlineData(-1)]
        [InlineData(4)]
        [InlineData(7)]
        [InlineData(8)]
        public void Callback_StatusNotFromAProvider_FailsWithPaymentStatusInvalid(int status)
        {
            Assert.Equal(DonorMessages.PaymentStatusInvalid, Assert.Single(new PaymentCallbackDTOValidator().Validate(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = status }).Errors).ErrorMessage);
        }

        /// <summary>A reason above 250 characters answers 400.</summary>
        [Fact]
        public void Callback_ReasonTooLong_FailsWithFailedReasonTooLong()
        {
            Assert.Equal(DonorMessages.FailedReasonTooLong, Assert.Single(new PaymentCallbackDTOValidator().Validate(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 2, FailedReason = new string('x', PaymentLimits.FailedReasonMaxLength + 1) }).Errors).ErrorMessage);
        }
    }
}
