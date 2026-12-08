namespace CatholicConnect.JobPortal.API.Tests.Validators.JobAlert
{
    /// <summary>
    /// Tests for the JobAlert validators (PHASE.md D6-2, D6-3): a valid alert with and without filters, and each failing rule with its catalog message (the name
    /// required and at most 100 after the trim the repository binds, Daily or Weekly, keywords up to 100, at most 6 employment and 3 workplace types, ids above 0 and not twice, a
    /// hiring kind of 1 to 4), the update id, the pause id and the Alert Jobs query.
    /// </summary>
    public class JobAlertValidatorsTests
    {
        /// <summary>Builds a valid alert with every filter set.</summary>
        /// <returns>The alert.</returns>
        private static JobAlertDTO Valid()
        {
            return new JobAlertDTO { Name = "Organist jobs", Frequency = 1, Search = "organ", CategoryId = 1, EmploymentTypeIds = [1, 2], WorkplaceTypeIds = [3], HiringKind = 2, DioceseId = 21 };
        }

        /// <summary>Validates an alert and answers the messages.</summary>
        /// <param name="input">The alert.</param>
        /// <returns>The error messages.</returns>
        private static List<string> Errors(JobAlertDTO input)
        {
            return [.. new JobAlertDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_WithEveryFilterOrNone_Passes()
        {
            Assert.Empty(Errors(Valid()));
            Assert.Empty(Errors(new JobAlertDTO { Name = "Every new job", Frequency = 2, EmploymentTypeIds = [], WorkplaceTypeIds = [] }));
        }

        [Theory]
        [InlineData("", JobPortalMessages.JobAlertNameRequired)]
        [InlineData("   ", JobPortalMessages.JobAlertNameRequired)]
        public void Name_Blank_Fails(string name, string message)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([message], Errors(input));
        }

        [Fact]
        public void Name_Over100AfterTrimming_Fails_And100WithSpacesAround_Passes()
        {
            var input = Valid();
            input.Name = new string('n', JobAlertLimits.NameMaxLength + 1);
            Assert.Equal([JobPortalMessages.JobAlertNameTooLong], Errors(input));
            input.Name = "  " + new string('n', JobAlertLimits.NameMaxLength) + "  ";
            Assert.Empty(Errors(input));
        }

        [Fact]
        public void Name_LengthIsMeasuredAfterTheTrimTheRepositoryBinds()
        {
            var input = Valid();
            input.Name = "\t\r\n " + new string('n', JobAlertLimits.NameMaxLength) + " \n";
            Assert.Empty(Errors(input));
            Assert.Equal(JobAlertLimits.NameMaxLength, ConversionHelper.TrimSqlWhitespace(input.Name)!.Length);
            input.Name = "\u00A0" + new string('n', JobAlertLimits.NameMaxLength);
            Assert.Equal([JobPortalMessages.JobAlertNameTooLong], Errors(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Frequency_NotDailyOrWeekly_Fails(int frequency)
        {
            var input = Valid();
            input.Frequency = frequency;

            Assert.Equal([JobPortalMessages.JobAlertFrequencyInvalid], Errors(input));
        }

        [Fact]
        public void Search_Over100_Fails()
        {
            var input = Valid();
            input.Search = new string('s', JobAlertLimits.SearchMaxLength + 1);

            Assert.Equal([JobPortalMessages.JobAlertSearchTooLong], Errors(input));
        }

        [Fact]
        public void TypeLists_TooMany_FailWithTheirOwnMessage()
        {
            var input = Valid();
            input.EmploymentTypeIds = [1, 2, 3, 4, 5, 6, 7];
            input.WorkplaceTypeIds = [1, 2, 3, 4];

            Assert.Equal([JobPortalMessages.JobAlertEmploymentTypesTooMany, JobPortalMessages.JobAlertWorkplaceTypesTooMany], Errors(input));
        }

        [Theory]
        [InlineData("employment", 0, JobPortalMessages.JobAlertEmploymentTypeInvalid)]
        [InlineData("employment", 300, JobPortalMessages.JobAlertEmploymentTypeInvalid)]
        [InlineData("workplace", -1, JobPortalMessages.JobAlertWorkplaceTypeInvalid)]
        public void TypeLists_IdOutOfRange_Fails(string list, int id, string message)
        {
            var input = Valid();
            if (list == "employment")
            {
                input.EmploymentTypeIds = [id];
            }
            else
            {
                input.WorkplaceTypeIds = [id];
            }

            Assert.Equal([message], Errors(input));
        }

        [Fact]
        public void TypeLists_AnIdTwice_Fails()
        {
            var input = Valid();
            input.EmploymentTypeIds = [1, 1];
            input.WorkplaceTypeIds = [3, 3];

            Assert.Equal([JobPortalMessages.JobAlertEmploymentTypeInvalid, JobPortalMessages.JobAlertWorkplaceTypeInvalid], Errors(input));
        }

        [Theory]
        [InlineData(0, null, null, JobPortalMessages.JobAlertCategoryInvalid)]
        [InlineData(null, 5, null, JobPortalMessages.JobAlertHiringKindInvalid)]
        [InlineData(null, 0, null, JobPortalMessages.JobAlertHiringKindInvalid)]
        [InlineData(null, null, 0, JobPortalMessages.JobAlertDioceseInvalid)]
        public void SingleFilters_OutOfRange_Fail(int? categoryId, int? hiringKind, int? dioceseId, string message)
        {
            var input = Valid();
            input.CategoryId = categoryId ?? input.CategoryId;
            input.HiringKind = hiringKind ?? input.HiringKind;
            input.DioceseId = dioceseId ?? input.DioceseId;

            Assert.Equal([message], Errors(input));
        }

        [Fact]
        public void Update_IncludesTheAlertRulesAndNeedsAnId()
        {
            var validator = new JobAlertUpdateDTOValidator();

            Assert.True(validator.Validate(new JobAlertUpdateDTO { Id = 3, Name = "Organist", Frequency = 1 }).IsValid);
            Assert.Equal([JobPortalMessages.JobAlertNameRequired, JobPortalMessages.JobAlertNotFound], validator.Validate(new JobAlertUpdateDTO { Id = 0, Name = "", Frequency = 1 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Pause_NeedsAnId()
        {
            var validator = new JobAlertPauseDTOValidator();

            Assert.True(validator.Validate(new JobAlertPauseDTO { Id = 3, IsPaused = true }).IsValid);
            Assert.Equal([JobPortalMessages.JobAlertNotFound], validator.Validate(new JobAlertPauseDTO()).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void AlertJobsQuery_NeedsAnIdAndAPageOfAtMost50()
        {
            var validator = new JobAlertJobsQueryDTOValidator();

            Assert.True(validator.Validate(new JobAlertJobsQueryDTO { Id = 3, PageNumber = 1, PageSize = 50 }).IsValid);
            Assert.Contains(JobPortalMessages.SeekerPageSizeInvalid, validator.Validate(new JobAlertJobsQueryDTO { Id = 3, PageNumber = 1, PageSize = 51 }).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(JobPortalMessages.JobAlertNotFound, validator.Validate(new JobAlertJobsQueryDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
