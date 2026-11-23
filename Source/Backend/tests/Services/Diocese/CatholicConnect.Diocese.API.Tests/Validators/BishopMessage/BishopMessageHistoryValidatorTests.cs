namespace CatholicConnect.Diocese.API.Tests.Validators.BishopMessage
{
    /// <summary>
    /// Tests of the validators of the Bishop's message history: the history query, the version query and the restore body.
    /// </summary>
    public class BishopMessageHistoryValidatorTests
    {
        /// <summary>A default history query is valid.</summary>
        [Fact]
        public void HistoryQuery_Default_Passes()
        {
            Assert.Empty(new BishopMessageHistoryQueryDTOValidator().Validate(new BishopMessageHistoryQueryDTO()).Errors);
        }

        /// <summary>A date range that ends before it starts is refused with its message.</summary>
        [Fact]
        public void HistoryQuery_ToBeforeFrom_FailsWithDateRange()
        {
            var query = new BishopMessageHistoryQueryDTO { DateFrom = new DateTime(2026, 11, 20), DateTo = new DateTime(2026, 11, 10) };

            string[] messages = [.. new BishopMessageHistoryQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.BishopMessageHistoryDateRange], messages);
        }

        /// <summary>A name filter longer than the column is refused.</summary>
        [Fact]
        public void HistoryQuery_NameTooLong_FailsWithNameTooLong()
        {
            var query = new BishopMessageHistoryQueryDTO { UpdatedByName = new string('n', BishopMessageLimits.UpdatedByNameMaxLength + 1) };

            string[] messages = [.. new BishopMessageHistoryQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.BishopMessageHistoryNameTooLong], messages);
        }

        /// <summary>A page number below one is refused by the shared paging rules.</summary>
        [Fact]
        public void HistoryQuery_PageZero_Fails()
        {
            Assert.NotEmpty(new BishopMessageHistoryQueryDTOValidator().Validate(new BishopMessageHistoryQueryDTO { PageNumber = 0 }).Errors);
        }

        /// <summary>A version number of one or more passes; zero and negative fail.</summary>
        /// <param name="versionNo">The version number.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(40, true)]
        [InlineData(0, false)]
        [InlineData(-3, false)]
        public void VersionQuery_VersionNumber_IsOneOrMore(int versionNo, bool valid)
        {
            var errors = new BishopMessageVersionQueryDTOValidator().Validate(new BishopMessageVersionQueryDTO { VersionNo = versionNo }).Errors;

            Assert.Equal(valid, errors.Count == 0);
            Assert.All(errors, error => Assert.Equal(DioceseMessages.BishopMessageVersionRequired, error.ErrorMessage));
        }

        /// <summary>A restore body needs a version and a non-negative expected version.</summary>
        [Fact]
        public void RestoreBody_ValidAndInvalid_AreJudgedByTheirRules()
        {
            var validator = new BishopMessageRestoreDTOValidator();

            Assert.Empty(validator.Validate(new BishopMessageRestoreDTO { VersionNo = 2, ExpectedVersionNo = 4 }).Errors);
            Assert.Empty(validator.Validate(new BishopMessageRestoreDTO { VersionNo = 2 }).Errors);
            Assert.Equal([DioceseMessages.BishopMessageVersionRequired], validator.Validate(new BishopMessageRestoreDTO { VersionNo = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DioceseMessages.BishopMessageExpectedVersionInvalid], validator.Validate(new BishopMessageRestoreDTO { VersionNo = 2, ExpectedVersionNo = -1 }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A save body with a negative expected version is refused.</summary>
        [Fact]
        public void SaveBody_NegativeExpectedVersion_FailsWithExpectedVersionInvalid()
        {
            string[] messages = [.. new BishopMessageDTOValidator().Validate(new BishopMessageDTO { Message = "Peace.", ExpectedVersionNo = -1 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.BishopMessageExpectedVersionInvalid], messages);
        }
    }
}
