namespace CatholicConnect.Parish.API.Tests.Validators.Sacrament
{
    /// <summary>
    /// Tests for <see cref="SacramentQueryDTOValidator"/> and <see cref="SacramentMemberQueryDTOValidator"/>: the shared paging rules apply, a date range is accepted
    /// in order and refused when Date To is before Date From.
    /// </summary>
    public class SacramentValidatorTests
    {
        [Fact]
        public void Query_Defaults_AreValid()
        {
            Assert.True(new SacramentQueryDTOValidator().Validate(new SacramentQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_OrderedRangeOrOneEnd_IsValid()
        {
            var validator = new SacramentQueryDTOValidator();

            Assert.True(validator.Validate(new SacramentQueryDTO { FromDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), ToDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
            Assert.True(validator.Validate(new SacramentQueryDTO { FromDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
            Assert.True(validator.Validate(new SacramentQueryDTO { ToDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        }

        [Fact]
        public void Query_ToDateBeforeFromDate_FailsWithItsMessage()
        {
            var query = new SacramentQueryDTO { FromDate = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc), ToDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

            var messages = new SacramentQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.DateToBeforeDateFrom], messages);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsInvalid()
        {
            Assert.False(new SacramentQueryDTOValidator().Validate(new SacramentQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void MemberQuery_DefaultsAndASearch_AreValid()
        {
            Assert.True(new SacramentMemberQueryDTOValidator().Validate(new SacramentMemberQueryDTO { Search = "Pl" }).IsValid);
        }

        [Fact]
        public void MemberQuery_PageNumberZero_IsInvalid()
        {
            Assert.False(new SacramentMemberQueryDTOValidator().Validate(new SacramentMemberQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
