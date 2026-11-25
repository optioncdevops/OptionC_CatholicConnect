namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationPresenceQueryDTOValidator"/>, <see cref="CongregationMasterQueryDTOValidator"/> and
    /// <see cref="CongregationRequestQueryDTOValidator"/>: the defaults pass, the shared paging rules apply, and a status outside the known values is refused.
    /// </summary>
    public class CongregationQueryValidatorTests
    {
        [Fact]
        public void PresenceQuery_Defaults_Pass()
        {
            Assert.True(new CongregationPresenceQueryDTOValidator().Validate(new CongregationPresenceQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void PresenceQuery_KnownStatus_Passes(byte status)
        {
            Assert.True(new CongregationPresenceQueryDTOValidator().Validate(new CongregationPresenceQueryDTO { Status = status }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void PresenceQuery_UnknownStatus_FailsWithStatusInvalid(byte status)
        {
            var errors = new CongregationPresenceQueryDTOValidator().Validate(new CongregationPresenceQueryDTO { Status = status }).Errors;

            Assert.Equal(DPCommonMessages.CongregationStatusInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void PresenceQuery_PageZero_Fails()
        {
            Assert.False(new CongregationPresenceQueryDTOValidator().Validate(new CongregationPresenceQueryDTO { PageNumber = 0 }).IsValid);
        }

        [Fact]
        public void MasterQuery_SearchAtTheLimit_Passes()
        {
            Assert.True(new CongregationMasterQueryDTOValidator().Validate(new CongregationMasterQueryDTO { Search = new string('S', Constant.Paging.MaxSearchLength) }).IsValid);
        }

        [Fact]
        public void MasterQuery_SearchTooLong_FailsWithSearchTooLong()
        {
            var errors = new CongregationMasterQueryDTOValidator().Validate(new CongregationMasterQueryDTO { Search = new string('S', Constant.Paging.MaxSearchLength + 1) }).Errors;

            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(errors).ErrorMessage);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        public void RequestQuery_KnownStatus_Passes(byte status)
        {
            Assert.True(new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { Status = status }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void RequestQuery_UnknownStatus_FailsWithStatusInvalid(byte status)
        {
            var errors = new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { Status = status }).Errors;

            Assert.Equal(DPCommonMessages.CongregationStatusInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void RequestQuery_PageSizeTooLarge_Fails()
        {
            Assert.False(new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { PageSize = 10_000 }).IsValid);
        }
    }
}
