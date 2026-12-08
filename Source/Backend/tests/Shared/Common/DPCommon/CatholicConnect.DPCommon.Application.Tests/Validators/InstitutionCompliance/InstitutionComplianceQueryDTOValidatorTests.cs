namespace CatholicConnect.DPCommon.Application.Tests.Validators.InstitutionCompliance
{
    /// <summary>
    /// Tests for <see cref="InstitutionComplianceQueryDTOValidator"/> (Safe Environment Compliance report, IN5): an empty query passes, the sort whitelist, the owner kind 1 to 4,
    /// a positive type and the compliance filter 1 to 3.
    /// </summary>
    public class InstitutionComplianceQueryDTOValidatorTests
    {
        private readonly InstitutionComplianceQueryDTOValidator _validator = new();

        [Fact]
        public void EmptyQuery_IsValid()
        {
            Assert.True(_validator.Validate(new InstitutionComplianceQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(InstitutionComplianceLimits.SortByName, true)]
        [InlineData(InstitutionComplianceLimits.SortByCompliance, true)]
        [InlineData(InstitutionComplianceLimits.SortByAttention, true)]
        [InlineData("closedOn", false)]
        public void SortBy_Whitelist(string sortBy, bool valid)
        {
            Assert.Equal(valid, _validator.Validate(new InstitutionComplianceQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Theory]
        [InlineData((byte)1, true)]
        [InlineData((byte)3, true)]
        [InlineData((byte)0, false)]
        [InlineData((byte)4, false)]
        public void ComplianceStatus_OneToThree(byte status, bool valid)
        {
            Assert.Equal(valid, _validator.Validate(new InstitutionComplianceQueryDTO { ComplianceStatus = status }).IsValid);
        }

        [Fact]
        public void SponsorKindOrType_OutOfRange_IsRefused()
        {
            var errors = _validator.Validate(new InstitutionComplianceQueryDTO { SponsorKind = 9, InstitutionTypeId = 0 }).Errors;

            Assert.Equal(2, errors.Count(error => error.ErrorMessage == DPCommonMessages.SelectionInvalid));
        }
    }
}
