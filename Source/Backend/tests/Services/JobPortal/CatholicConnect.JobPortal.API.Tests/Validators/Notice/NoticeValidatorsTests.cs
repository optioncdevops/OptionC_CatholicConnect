namespace CatholicConnect.JobPortal.API.Tests.Validators.Notice
{
    /// <summary>
    /// Tests for NoticeQueryDTOValidator (PHASE.md D5-11): the shared paging rules and a page size of at most 50.
    /// </summary>
    public class NoticeValidatorsTests
    {
        [Fact]
        public void NoticeQuery_PagingRules()
        {
            var validator = new NoticeQueryDTOValidator();
            Assert.True(validator.Validate(new NoticeQueryDTO { UnreadOnly = true, PageSize = 50 }).IsValid);
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(validator.Validate(new NoticeQueryDTO { PageSize = 51 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new NoticeQueryDTO { PageNumber = 0 }).Errors).ErrorMessage);
        }
    }
}
