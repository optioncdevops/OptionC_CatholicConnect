namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for the query validators of the Works tab (<see cref="CongregationWorkQueryDTOValidator"/>, <see cref="CongregationWorkOptionsQueryDTOValidator"/>): a query
    /// with a presence passes, the presence is required, the shared paging rules apply, an invalid work type filter and a too long search are refused.
    /// </summary>
    public class CongregationWorkQueryValidatorTests
    {
        [Fact]
        public void Queries_Valid_Pass()
        {
            Assert.True(new CongregationWorkQueryDTOValidator().Validate(new CongregationWorkQueryDTO { PresenceId = 3, IsActive = true, WorkTypeId = 2 }).IsValid);
            Assert.True(new CongregationWorkOptionsQueryDTOValidator().Validate(new CongregationWorkOptionsQueryDTO()).IsValid);
            Assert.True(new CongregationWorkOptionsQueryDTOValidator().Validate(new CongregationWorkOptionsQueryDTO { Search = "St" }).IsValid);
        }

        [Fact]
        public void WorkQuery_WithoutAPresence_FailsWithRequired()
        {
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationWorkQueryDTOValidator().Validate(new CongregationWorkQueryDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void WorkQuery_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(new CongregationWorkQueryDTOValidator().Validate(new CongregationWorkQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
        }

        [Fact]
        public void WorkQuery_InvalidWorkType_Fails()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(new CongregationWorkQueryDTOValidator().Validate(new CongregationWorkQueryDTO { PresenceId = 3, WorkTypeId = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void OptionsQuery_SearchTooLong_Fails()
        {
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(new CongregationWorkOptionsQueryDTOValidator().Validate(new CongregationWorkOptionsQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }).Errors).ErrorMessage);
        }
    }
}
