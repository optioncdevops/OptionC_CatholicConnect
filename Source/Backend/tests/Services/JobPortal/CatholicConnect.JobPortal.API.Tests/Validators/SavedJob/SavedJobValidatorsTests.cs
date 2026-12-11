namespace CatholicConnect.JobPortal.API.Tests.Validators.SavedJob
{
    /// <summary>
    /// Tests for <see cref="SeekerPageQueryDTOValidator"/> (Saved Jobs, Recently Viewed): a page of 1 to 50 rows passes; a larger page or a page number below 1
    /// is refused with its catalog message.
    /// </summary>
    public class SavedJobValidatorsTests
    {
        [Fact]
        public void Page_UpToFifty_IsValid()
        {
            Assert.True(new SeekerPageQueryDTOValidator().Validate(new SeekerPageQueryDTO { PageSize = JobSearchLimits.PageSizeMax }).IsValid);
        }

        [Fact]
        public void Page_OutOfRange_IsRefused()
        {
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(new SeekerPageQueryDTOValidator().Validate(new SeekerPageQueryDTO { PageSize = JobSearchLimits.PageSizeMax + 1 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(new SeekerPageQueryDTOValidator().Validate(new SeekerPageQueryDTO { PageNumber = 0 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Page_SharedPagingRules_AreIncluded()
        {
            var validator = new SeekerPageQueryDTOValidator();

            Assert.Equal(ValidationMessages.PageSizeInvalid, Assert.Single(validator.Validate(new SeekerPageQueryDTO { PageSize = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberTooLarge, Assert.Single(validator.Validate(new SeekerPageQueryDTO { PageNumber = Paging.MaxPageNumber + 1 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(validator.Validate(new SeekerPageQueryDTO { SortBy = "x y" }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(validator.Validate(new SeekerPageQueryDTO { Search = new string('a', Paging.MaxSearchLength + 1) }).Errors).ErrorMessage);
        }
    }
}
