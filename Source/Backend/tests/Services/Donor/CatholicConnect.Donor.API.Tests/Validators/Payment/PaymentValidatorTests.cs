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

        /// <summary>Pending and unknown codes cannot come from a provider.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [InlineData(-1)]
        [InlineData(7)]
        [InlineData(8)]
        public void Callback_StatusNotFromAProvider_FailsWithPaymentStatusInvalid(int status)
        {
            Assert.Equal(DonorMessages.PaymentStatusInvalid, Assert.Single(new PaymentCallbackDTOValidator().Validate(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = status }).Errors).ErrorMessage);
        }

        /// <summary>The later moves of contract 5 are accepted: a void (4), a reversal (5), a dispute (6) and an ACH return (2).</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void Callback_LaterMoves_AreValid(int status)
        {
            Assert.True(new PaymentCallbackDTOValidator().Validate(new PaymentCallbackDTO { ProviderReference = "MM-1", PaymentStatusId = status }).IsValid);
        }

        /// <summary>The echoed donation and payer of a callback (contract v2) may be 0 but never negative.</summary>
        [Fact]
        public void Callback_EchoedIds_AreNotNegative()
        {
            var validator = new PaymentCallbackDTOValidator();

            Assert.True(validator.Validate(new PaymentCallbackDTO { ProviderReference = "MM-1", PaymentStatusId = 3, PaymentId = 501, PartnerUserId = 1396 }).IsValid);
            Assert.Equal(DonorMessages.PaymentCallbackIdsInvalid, Assert.Single(validator.Validate(new PaymentCallbackDTO { ProviderReference = "MM-1", PaymentStatusId = 3, PaymentId = -1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentCallbackIdsInvalid, Assert.Single(validator.Validate(new PaymentCallbackDTO { ProviderReference = "MM-1", PaymentStatusId = 3, PartnerUserId = -1 }).Errors).ErrorMessage);
        }

        /// <summary>A settings push needs both ids above 0.</summary>
        [Fact]
        public void OrganizationSettings_Ids_AreRequired()
        {
            var validator = new PaymentOrganizationSettingsDTOValidator();

            Assert.True(validator.Validate(new PaymentOrganizationSettingsDTO { PartnerOrganizationId = 1040, MMOrganizationId = 77, IsActive = true, IsCardEnabled = true }).IsValid);
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(validator.Validate(new PaymentOrganizationSettingsDTO { MMOrganizationId = 77 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ProviderOrganizationRequired, Assert.Single(validator.Validate(new PaymentOrganizationSettingsDTO { PartnerOrganizationId = 1040 }).Errors).ErrorMessage);
        }

        /// <summary>An account set-up and a registration need an organisation id above 0.</summary>
        [Fact]
        public void SetupAndRegister_Organization_IsRequired()
        {
            Assert.True(new PaymentAccountSetupDTOValidator().Validate(new PaymentAccountSetupDTO { OrganizationId = 1040 }).IsValid);
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new PaymentAccountSetupDTOValidator().Validate(new PaymentAccountSetupDTO()).Errors).ErrorMessage);
            Assert.True(new PaymentOrganizationRegisterDTOValidator().Validate(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 }).IsValid);
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new PaymentOrganizationRegisterDTOValidator().Validate(new PaymentOrganizationRegisterDTO { OrganizationId = -1 }).Errors).ErrorMessage);
        }

        /// <summary>A well-formed return is valid; each malformed field answers its message.</summary>
        [Fact]
        public void Return_Fields_AreChecked()
        {
            var validator = new PaymentReturnDTOValidator();
            var valid = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "MM-1", TotalAmount = "10.00", T = 1_800_000_000, Sig = new string('a', PaymentLimits.SignatureLength) };

            Assert.True(validator.Validate(valid).IsValid);
            Assert.Equal(DonorMessages.PaymentReturnIdInvalid, Assert.Single(validator.Validate(new PaymentReturnDTO { PaymentId = -1, PartnerUserId = 1, T = 1, Sig = valid.Sig }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnResultInvalid, Assert.Single(validator.Validate(new PaymentReturnDTO { ResultCode = 3, PartnerUserId = 1, T = 1, Sig = valid.Sig }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ProviderReferenceTooLong, Assert.Single(validator.Validate(new PaymentReturnDTO { PartnerUserId = 1, RefId = new string('r', PaymentLimits.ProviderReferenceMaxLength + 1), T = 1, Sig = valid.Sig }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnAmountTooLong, Assert.Single(validator.Validate(new PaymentReturnDTO { PartnerUserId = 1, TotalAmount = new string('1', PaymentLimits.ReturnAmountMaxLength + 1), T = 1, Sig = valid.Sig }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnTimeRequired, Assert.Single(validator.Validate(new PaymentReturnDTO { PartnerUserId = 1, Sig = valid.Sig }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnSignatureInvalid, Assert.Single(validator.Validate(new PaymentReturnDTO { PartnerUserId = 1, T = 1, Sig = new string('z', PaymentLimits.SignatureLength) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnSignatureInvalid, Assert.Single(validator.Validate(new PaymentReturnDTO { PartnerUserId = 1, T = 1, Sig = "ab" }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentReturnPartnerRequired, Assert.Single(validator.Validate(new PaymentReturnDTO { T = 1, Sig = valid.Sig }).Errors).ErrorMessage);
        }

        /// <summary>A reason above 250 characters answers 400.</summary>
        [Fact]
        public void Callback_ReasonTooLong_FailsWithFailedReasonTooLong()
        {
            Assert.Equal(DonorMessages.FailedReasonTooLong, Assert.Single(new PaymentCallbackDTOValidator().Validate(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 2, FailedReason = new string('x', PaymentLimits.FailedReasonMaxLength + 1) }).Errors).ErrorMessage);
        }
    }
}
