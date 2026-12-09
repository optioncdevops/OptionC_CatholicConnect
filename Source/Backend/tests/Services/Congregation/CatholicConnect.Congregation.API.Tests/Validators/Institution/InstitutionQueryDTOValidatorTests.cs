namespace CatholicConnect.Congregation.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionQueryDTOValidator"/> (the Institutions list of the Congregation portal): a plain query and every whitelisted sort pass; the shared paging
    /// rule applies; an unknown sort, an owner kind outside 1 to 4, a type of 0 and an owning presence that is not positive are refused; the Parish portal tab is ignored.
    /// </summary>
    public class InstitutionQueryDTOValidatorTests
    {
        private readonly InstitutionQueryDTOValidator _validator = new();

        /// <summary>No sort and every whitelisted sort pass.</summary>
        /// <param name="sortBy">The sort column.</param>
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
            Assert.True(_validator.Validate(new InstitutionQueryDTO { SortBy = sortBy, SponsorKind = 3, InstitutionTypeId = 2, IsActive = true }).IsValid);
        }

        /// <summary>A sort outside the whitelist is refused with the shared sort message.</summary>
        [Fact]
        public void Query_UnknownSort_FailsWithSortByInvalid()
        {
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SortBy = "code" }).Errors).ErrorMessage);
        }

        /// <summary>The shared paging rule applies.</summary>
        [Fact]
        public void Query_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(_validator.Validate(new InstitutionQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>An owner kind outside 1 to 4 is refused.</summary>
        /// <param name="kind">The owner kind filter.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Query_OwnerKindOutOfRange_Fails(byte kind)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SponsorKind = kind }).Errors).ErrorMessage);
        }

        /// <summary>A type of 0 is refused.</summary>
        [Fact]
        public void Query_TypeZero_Fails()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { InstitutionTypeId = 0 }).Errors).ErrorMessage);
        }

        /// <summary>A positive owning presence passes.</summary>
        [Fact]
        public void Query_PositivePresence_Passes()
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { SponsorPresenceId = 7 }).IsValid);
        }

        /// <summary>An owning presence that is not positive is refused.</summary>
        /// <param name="presenceId">The owning presence filter.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_PresenceNotPositive_Fails(int presenceId)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SponsorPresenceId = presenceId }).Errors).ErrorMessage);
        }

        /// <summary>The Parish portal tab is ignored for the Congregation portal, whatever its value.</summary>
        /// <param name="relation">The tab value.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(9)]
        public void Query_ParishRelation_IsIgnored(byte relation)
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { ParishRelation = relation }).IsValid);
        }
    }
}
