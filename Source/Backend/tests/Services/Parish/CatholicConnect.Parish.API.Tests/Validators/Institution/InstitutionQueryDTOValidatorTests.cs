namespace CatholicConnect.Parish.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionQueryDTOValidator"/> of the Parish portal: a plain query, every whitelisted sort and every tab (ParishRelation 1 to 3) pass; the shared
    /// paging rule applies; an unknown sort, a tab outside 1 to 3, an owner kind outside 1 to 4, a type of 0 and an owning presence that is not positive are refused.
    /// </summary>
    public class InstitutionQueryDTOValidatorTests
    {
        private readonly InstitutionQueryDTOValidator _validator = new();

        [Theory]
        [InlineData(null)]
        [InlineData(InstitutionRegisterLimits.SortByName)]
        [InlineData(InstitutionRegisterLimits.SortByType)]
        [InlineData(InstitutionRegisterLimits.SortByOwner)]
        [InlineData(InstitutionRegisterLimits.SortByParish)]
        [InlineData(InstitutionRegisterLimits.SortByEstablishedOn)]
        [InlineData(InstitutionRegisterLimits.SortByStatus)]
        public void Query_ValidSort_Passes(string? sortBy)
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { SortBy = sortBy, SponsorKind = 2, InstitutionTypeId = 2, IsActive = true }).IsValid);
        }

        [Theory]
        [InlineData((byte)InstitutionParishRelation.Owned)]
        [InlineData((byte)InstitutionParishRelation.LocatedIn)]
        [InlineData((byte)InstitutionParishRelation.Supported)]
        public void Query_EveryTab_Passes(byte relation)
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { ParishRelation = relation }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Query_TabOutOfRange_Fails(byte relation)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { ParishRelation = relation }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_UnknownSort_FailsWithSortByInvalid()
        {
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SortBy = "code" }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(_validator.Validate(new InstitutionQueryDTO { PageSize = 0 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Query_OwnerKindOutOfRange_Fails(byte kind)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SponsorKind = kind }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_TypeZero_Fails()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { InstitutionTypeId = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PositivePresence_Passes()
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { SponsorPresenceId = 7 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_PresenceNotPositive_Fails(int presenceId)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SponsorPresenceId = presenceId }).Errors).ErrorMessage);
        }
    }
}
