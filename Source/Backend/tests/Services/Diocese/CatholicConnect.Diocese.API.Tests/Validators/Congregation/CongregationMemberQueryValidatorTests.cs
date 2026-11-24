namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for the query validators of the Members tab and the Add Member person search (<see cref="CongregationMemberQueryDTOValidator"/>,
    /// <see cref="CongregationMemberPersonQueryDTOValidator"/>): a query with a presence passes, the presence is required, the shared paging rules apply, a status outside
    /// 1 to 7 and a search text longer than the parameter are refused.
    /// </summary>
    public class CongregationMemberQueryValidatorTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData((byte)1)]
        [InlineData((byte)7)]
        public void MemberQuery_WithAPresenceAndAValidStatus_Passes(byte? status)
        {
            Assert.True(new CongregationMemberQueryDTOValidator().Validate(new CongregationMemberQueryDTO { PresenceId = 3, MemberStatus = status }).IsValid);
        }

        [Fact]
        public void MemberQuery_WithoutAPresence_FailsWithRequired()
        {
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationMemberQueryDTOValidator().Validate(new CongregationMemberQueryDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void MemberQuery_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(new CongregationMemberQueryDTOValidator().Validate(new CongregationMemberQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)8)]
        public void MemberQuery_UnknownStatus_FailsWithItsMessage(byte status)
        {
            var errors = new CongregationMemberQueryDTOValidator().Validate(new CongregationMemberQueryDTO { PresenceId = 3, MemberStatus = status }).Errors;

            Assert.Equal(DPCommonMessages.MemberStatusInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void PersonQuery_EmptyOrShortSearch_Passes()
        {
            Assert.True(new CongregationMemberPersonQueryDTOValidator().Validate(new CongregationMemberPersonQueryDTO()).IsValid);
            Assert.True(new CongregationMemberPersonQueryDTOValidator().Validate(new CongregationMemberPersonQueryDTO { Search = "Jo" }).IsValid);
        }

        [Fact]
        public void PersonQuery_SearchTooLong_Fails()
        {
            var errors = new CongregationMemberPersonQueryDTOValidator().Validate(new CongregationMemberPersonQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).Errors;

            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(errors).ErrorMessage);
        }
    }
}
