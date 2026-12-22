namespace CatholicConnect.JobPortal.API.Tests.Validators.JobSearch
{
    /// <summary>
    /// Tests for the Find Jobs and employer validators (PHASE.md D4-2, D4-4): a valid query passes, and each rule refuses its own bad value with its catalog
    /// message (the page size cap of 50, the sort 1 to 3, every filter choice, the employer keys).
    /// </summary>
    public class JobSearchValidatorsTests
    {
        /// <summary>Validates a Find Jobs query and returns the error messages.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(FindJobsQueryDTO query)
        {
            return [.. new FindJobsQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void FindJobs_EveryFilterSet_IsValid()
        {
            Assert.Empty(ErrorsOf(new FindJobsQueryDTO()));
            Assert.Empty(ErrorsOf(new FindJobsQueryDTO
            {
                Search = "teacher",
                SortBy = JobSearchLimits.SortTitle,
                CategoryId = 4,
                EmploymentTypeIds = [1, 2, 3, 4, 5, 6],
                WorkplaceTypeIds = [1, 2, 3],
                HiringKind = (int)HiringKind.Organization,
                DioceseId = 9,
                PostedWithinDays = 30,
                ClosingWithinDays = 7,
                PageNumber = 2,
                PageSize = JobSearchLimits.PageSizeMax
            }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(JobSearchLimits.PageSizeMax + 1)]
        public void FindJobs_PageSizeOutOfRange_IsRefused(int pageSize)
        {
            Assert.Equal([JobPortalMessages.SeekerPageSizeInvalid], ErrorsOf(new FindJobsQueryDTO { PageSize = pageSize }));
        }

        [Fact]
        public void FindJobs_PageAndSearch_AreChecked()
        {
            Assert.Equal([ValidationMessages.PageNumberInvalid], ErrorsOf(new FindJobsQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], ErrorsOf(new FindJobsQueryDTO { Search = new string('a', JobSearchLimits.SearchMaxLength + 1) }));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("4")]
        [InlineData("Title")]
        public void FindJobs_UnknownSort_IsRefused(string sortBy)
        {
            Assert.Equal([JobPortalMessages.JobSortInvalid], ErrorsOf(new FindJobsQueryDTO { SortBy = sortBy }));
        }

        [Fact]
        public void FindJobs_EachBadFilter_IsRefused()
        {
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { CategoryId = 0 }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { EmploymentTypeIds = [1, 1] }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { EmploymentTypeIds = [1, 2, 3, 4, 5, 6, 7] }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { WorkplaceTypeIds = [1, 2, 3, 4] }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { WorkplaceTypeIds = [0] }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { HiringKind = 5 }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { DioceseId = -1 }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { PostedWithinDays = 2 }));
            Assert.Equal([JobPortalMessages.JobFilterInvalid], ErrorsOf(new FindJobsQueryDTO { ClosingWithinDays = 30 }));
        }

        [Fact]
        public void EmployerKey_ValidAndInvalid()
        {
            Assert.True(new EmployerKeyDTOValidator().Validate(new EmployerKeyDTO { UnitKind = (int)HiringKind.Organization, UnitId = 3 }).IsValid);
            Assert.Equal(JobPortalMessages.EmployerKeyInvalid, Assert.Single(new EmployerKeyDTOValidator().Validate(new EmployerKeyDTO { UnitKind = (int)HiringKind.Organization + 1, UnitId = 3 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.EmployerKeyInvalid, Assert.Single(new EmployerKeyDTOValidator().Validate(new EmployerKeyDTO { UnitKind = 1, UnitId = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void EmployerJobs_KeysAndPageSize_AreChecked()
        {
            Assert.True(new EmployerJobsQueryDTOValidator().Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, PageSize = 50 }).IsValid);
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(new EmployerJobsQueryDTOValidator().Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, PageSize = 51 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.EmployerKeyInvalid, Assert.Single(new EmployerJobsQueryDTOValidator().Validate(new EmployerJobsQueryDTO { UnitKind = 0, UnitId = 3 }).Errors).ErrorMessage);
        }

        [Fact]
        public void EmployerJobs_SharedPagingRules_AreIncluded()
        {
            var validator = new EmployerJobsQueryDTOValidator();

            Assert.Equal(ValidationMessages.PageSizeInvalid, Assert.Single(validator.Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, PageSize = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, PageNumber = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberTooLarge, Assert.Single(validator.Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, PageNumber = Paging.MaxPageNumber + 1 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(validator.Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, SortBy = "1;drop" }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(validator.Validate(new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 3, Search = new string('a', Paging.MaxSearchLength + 1) }).Errors).ErrorMessage);
        }

        [Fact]
        public void EmployerKeyValidator_ServesBothDtosThroughTheInterface()
        {
            var validator = new EmployerKeyValidator();

            Assert.True(validator.Validate(new EmployerKeyDTO { UnitKind = (int)HiringKind.Diocese, UnitId = 1 }).IsValid);
            Assert.True(validator.Validate(new EmployerJobsQueryDTO { UnitKind = (int)HiringKind.Parish, UnitId = 1 }).IsValid);
            Assert.Equal(2, validator.Validate(new EmployerJobsQueryDTO { UnitKind = 9, UnitId = -1 }).Errors.Count);
        }
    }
}
