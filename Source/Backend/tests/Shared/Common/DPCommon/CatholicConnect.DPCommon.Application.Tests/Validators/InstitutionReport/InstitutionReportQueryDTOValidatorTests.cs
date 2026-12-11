namespace CatholicConnect.DPCommon.Application.Tests.Validators.InstitutionReport
{
    /// <summary>
    /// Tests for <see cref="InstitutionReportQueryDTOValidator"/> (Institutions phase IN4): a query with every filter passes, every sort column of the procedure passes, and each
    /// rule refuses with its catalog message.
    /// </summary>
    public class InstitutionReportQueryDTOValidatorTests
    {
        private readonly InstitutionReportQueryDTOValidator _validator = new();

        [Fact]
        public void Valid_WithEveryFilter_Passes()
        {
            var query = new InstitutionReportQueryDTO { SponsorKind = 4, InstitutionTypeId = 2, LocatedInParishId = 12, IsActive = true, ParishRelation = 3, Search = "St", SortBy = "closedOn", SortDescending = true };

            Assert.True(_validator.Validate(query).IsValid);
            Assert.True(_validator.Validate(new InstitutionReportQueryDTO()).IsValid);
        }

        [Fact]
        public void EverySortColumn_Passes()
        {
            Assert.All(InstitutionReportLimits.SortColumns, column => Assert.True(_validator.Validate(new InstitutionReportQueryDTO { SortBy = column }).IsValid));
        }

        [Fact]
        public void UnknownSortColumn_Fails()
        {
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(_validator.Validate(new InstitutionReportQueryDTO { SortBy = "staff" }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)5)]
        public void SponsorKindOutOfRange_Fails(byte kind)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionReportQueryDTO { SponsorKind = kind }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)4)]
        public void ParishRelationOutOfRange_Fails(byte relation)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionReportQueryDTO { ParishRelation = relation }).Errors).ErrorMessage);
        }

        [Fact]
        public void NonPositiveTypeAndParish_Fail()
        {
            var errors = _validator.Validate(new InstitutionReportQueryDTO { InstitutionTypeId = 0, LocatedInParishId = -1 }).Errors;

            Assert.Equal(2, errors.Count);
            Assert.All(errors, error => Assert.Equal(DPCommonMessages.SelectionInvalid, error.ErrorMessage));
        }

        [Fact]
        public void PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(_validator.Validate(new InstitutionReportQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
