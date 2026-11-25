namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationFormationQueryDTOValidator"/> (the Formation tab): a query with a presence passes with or without a stage filter (the new men's stages
    /// included), the presence is required, the shared paging rules apply, and a stage filter that is not a positive identifier is refused.
    /// </summary>
    public class CongregationFormationQueryValidatorTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData(1)]
        [InlineData(15)]
        [InlineData(17)]
        public void Query_WithAPresenceAndAValidStage_Passes(int? stage)
        {
            Assert.True(new CongregationFormationQueryDTOValidator().Validate(new CongregationFormationQueryDTO { PresenceId = 3, FormationStageId = stage }).IsValid);
        }

        [Fact]
        public void Query_WithoutAPresence_FailsWithRequired()
        {
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationFormationQueryDTOValidator().Validate(new CongregationFormationQueryDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(new CongregationFormationQueryDTOValidator().Validate(new CongregationFormationQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
        }

        [Fact]
        public void Query_SearchTooLong_Fails()
        {
            Assert.False(new CongregationFormationQueryDTOValidator().Validate(new CongregationFormationQueryDTO { PresenceId = 3, Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_StageNotPositive_FailsWithItsMessage(int stage)
        {
            var errors = new CongregationFormationQueryDTOValidator().Validate(new CongregationFormationQueryDTO { PresenceId = 3, FormationStageId = stage }).Errors;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(errors).ErrorMessage);
        }
    }
}
