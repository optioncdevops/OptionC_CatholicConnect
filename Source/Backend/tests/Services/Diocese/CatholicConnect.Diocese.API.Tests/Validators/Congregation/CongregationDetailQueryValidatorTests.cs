namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for the query validators of the Houses, Parishes and Documents tabs (<see cref="CongregationHouseQueryDTOValidator"/>,
    /// <see cref="CongregationParishQueryDTOValidator"/>, <see cref="CongregationParishOptionQueryDTOValidator"/>, <see cref="CongregationDocumentQueryDTOValidator"/>):
    /// a query with a presence passes, the presence is required, the shared paging rules apply, and unknown filter values are refused.
    /// </summary>
    public class CongregationDetailQueryValidatorTests
    {
        [Fact]
        public void Queries_WithAPresence_Pass()
        {
            Assert.True(new CongregationHouseQueryDTOValidator().Validate(new CongregationHouseQueryDTO { PresenceId = 3, IsActive = true }).IsValid);
            Assert.True(new CongregationParishQueryDTOValidator().Validate(new CongregationParishQueryDTO { PresenceId = 3, LinkKind = 2, Status = 2 }).IsValid);
            Assert.True(new CongregationDocumentQueryDTOValidator().Validate(new CongregationDocumentQueryDTO { PresenceId = 3, DocumentTypeId = 1 }).IsValid);
            Assert.True(new CongregationParishOptionQueryDTOValidator().Validate(new CongregationParishOptionQueryDTO()).IsValid);
            Assert.True(new CongregationParishOptionQueryDTOValidator().Validate(new CongregationParishOptionQueryDTO { PresenceId = 3, Search = "St" }).IsValid);
        }

        [Fact]
        public void Queries_WithoutAPresence_FailWithRequired()
        {
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationHouseQueryDTOValidator().Validate(new CongregationHouseQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationParishQueryDTOValidator().Validate(new CongregationParishQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationDocumentQueryDTOValidator().Validate(new CongregationDocumentQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(new CongregationParishOptionQueryDTOValidator().Validate(new CongregationParishOptionQueryDTO { PresenceId = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Queries_PageSizeZero_FailOnTheSharedPagingRule()
        {
            Assert.False(new CongregationHouseQueryDTOValidator().Validate(new CongregationHouseQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
            Assert.False(new CongregationParishQueryDTOValidator().Validate(new CongregationParishQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
            Assert.False(new CongregationDocumentQueryDTOValidator().Validate(new CongregationDocumentQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void ParishQuery_UnknownKindOrStatus_FailWithTheirMessages(byte value)
        {
            var kind = new CongregationParishQueryDTOValidator().Validate(new CongregationParishQueryDTO { PresenceId = 3, LinkKind = value }).Errors;
            var status = new CongregationParishQueryDTOValidator().Validate(new CongregationParishQueryDTO { PresenceId = 3, Status = value }).Errors;

            Assert.Equal(DPCommonMessages.LinkKindInvalid, Assert.Single(kind).ErrorMessage);
            Assert.Equal(DPCommonMessages.CongregationStatusInvalid, Assert.Single(status).ErrorMessage);
        }

        [Fact]
        public void DocumentQuery_TypeNotPositive_Fails()
        {
            var errors = new CongregationDocumentQueryDTOValidator().Validate(new CongregationDocumentQueryDTO { PresenceId = 3, DocumentTypeId = 0 }).Errors;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void ParishOptionQuery_SearchTooLong_Fails()
        {
            var errors = new CongregationParishOptionQueryDTOValidator().Validate(new CongregationParishOptionQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).Errors;

            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(errors).ErrorMessage);
        }
    }
}
