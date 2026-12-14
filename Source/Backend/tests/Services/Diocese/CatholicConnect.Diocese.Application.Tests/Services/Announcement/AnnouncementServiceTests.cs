namespace CatholicConnect.Diocese.Application.Tests.Services.Announcement
{
    /// <summary>
    /// Tests for <see cref="AnnouncementService"/>: every outcome of the announcement screens with its status code and message, including the author rule (403), the audience rule (422), the
    /// title rule (409), the previous-announcements right (403) and the visibility answers (404).
    /// </summary>
    public class AnnouncementServiceTests
    {
        private readonly FakeAnnouncementRepository _repository = new();
        private readonly FakeFeatureAccessService _access = new();

        private AnnouncementService Service(UserContextData? user = null)
        {
            return new AnnouncementService(_repository, _access, user ?? TestUsers.SignedIn(), NullLogger<AnnouncementService>.Instance);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_CurrentAnnouncements_ReturnsThePageAndAsksNoRight()
        {
            var result = await Service().GetAnnouncementListAsync(new AnnouncementQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<AnnouncementSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
            Assert.Equal(0, _access.Checks);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_RangeWithTheWriteRight_ReturnsThePage()
        {
            var query = new AnnouncementQueryDTO { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) };

            var result = await Service().GetAnnouncementListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _access.Checks);
            Assert.Equal(DioceseFeature.Announcements, _access.LastFeature);
            Assert.True(_access.LastRequiresWrite);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_RangeWithoutTheWriteRight_ReturnsForbiddenWithoutReadingData()
        {
            _access.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Service().GetAnnouncementListAsync(new AnnouncementQueryDTO { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.AnnouncementRangeForbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_RangeAndTheAccessCheckFails_ReturnsItsStatus()
        {
            _access.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Service().GetAnnouncementListAsync(new AnnouncementQueryDTO { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetAnnouncementListAsync(new AnnouncementQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAnnouncementListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAnnouncementListAsync(new AnnouncementQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetAnnouncementByIdAsync_Found_ReturnsTheAnnouncement()
        {
            _repository.Announcement = new AnnouncementResult { Id = 5, IsAuthor = true };

            var result = await Service().GetAnnouncementByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Announcement, result.ResultData);
        }

        [Fact]
        public async Task GetAnnouncementByIdAsync_NotFoundOrNotVisible_ReturnsNotFound()
        {
            var result = await Service().GetAnnouncementByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetAnnouncementByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAnnouncementByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAnnouncementByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAnnouncementByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetAnnouncementOptionsAsync_SignedIn_ReturnsTheOptions()
        {
            var result = await Service().GetAnnouncementOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, Assert.IsType<List<AnnouncementOptionResult>>(result.ResultData).Count);
        }

        [Fact]
        public async Task GetAnnouncementOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAnnouncementOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAnnouncementOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAnnouncementOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddAnnouncementAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Fact]
        public async Task AddAnnouncementAsync_MarkupOutsideTheAllowList_IsRemovedBeforeTheSave()
        {
            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO { Content = "<p>Mass at 9</p><script>alert(1)</script><img src=x onerror=alert(2)><a href=\"javascript:alert(3)\">link</a>" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.NotNull(_repository.LastContent);
            Assert.Contains("Mass at 9", _repository.LastContent, StringComparison.Ordinal);
            Assert.DoesNotContain("script", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onerror", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<img", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AddAnnouncementAsync_PlainText_KeepsItsLineBreaks()
        {
            await Service().AddAnnouncementAsync(new AnnouncementDTO { Content = "First line\nSecond line" });

            Assert.Equal("First line\nSecond line", _repository.LastContent);
        }

        [Fact]
        public async Task UpdateAnnouncementAsync_MarkupOutsideTheAllowList_IsRemovedBeforeTheSave()
        {
            var result = await Service().UpdateAnnouncementAsync(new AnnouncementUpdateDTO { Id = 5, Content = "<b>Bold</b><iframe src=\"https://evil.example\"></iframe><div onclick=\"x()\">kept text</div>" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.NotNull(_repository.LastContent);
            Assert.Contains("<b>Bold</b>", _repository.LastContent, StringComparison.Ordinal);
            Assert.Contains("kept text", _repository.LastContent, StringComparison.Ordinal);
            Assert.DoesNotContain("iframe", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onclick", _repository.LastContent, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AddAnnouncementAsync_TitleExists_ReturnsConflict()
        {
            _repository.AddResult = (int)AnnouncementSaveStatus.TitleExists;

            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.AnnouncementTitleExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddAnnouncementAsync_AudienceNotOffered_ReturnsUnprocessableEntity()
        {
            _repository.AddResult = (int)AnnouncementSaveStatus.AudienceInvalid;

            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.AnnouncementAudienceInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task AddAnnouncementAsync_UnexpectedCode_ReturnsSaveFailed()
        {
            _repository.AddResult = (int)AnnouncementSaveStatus.NotFound;

            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddAnnouncementAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddAnnouncementAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddAnnouncementAsync(new AnnouncementDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(AnnouncementSaveStatus.Done, ErrorCodes.Success, "Updated successfully.")]
        [InlineData(AnnouncementSaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(AnnouncementSaveStatus.NotAuthor, ErrorCodes.Forbidden, "Only The Author Can Edit Or Delete This Announcement.")]
        [InlineData(AnnouncementSaveStatus.AudienceInvalid, ErrorCodes.UnprocessableEntity, "One Or More Selected Audiences Are Not Valid.")]
        [InlineData(AnnouncementSaveStatus.TitleExists, ErrorCodes.Conflict, "An Announcement With This Title Already Exists.")]
        public async Task UpdateAnnouncementAsync_EveryOutcome_MapsItsStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            _repository.Status = status;

            var result = await Service().UpdateAnnouncementAsync(new AnnouncementUpdateDTO { Id = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAnnouncementAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateAnnouncementAsync(new AnnouncementUpdateDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateAnnouncementAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAnnouncementAsync(new AnnouncementUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(AnnouncementSaveStatus.Done, ErrorCodes.Success, "Deleted successfully.")]
        [InlineData(AnnouncementSaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(AnnouncementSaveStatus.NotAuthor, ErrorCodes.Forbidden, "Only The Author Can Edit Or Delete This Announcement.")]
        public async Task DeleteAnnouncementAsync_EveryOutcome_MapsItsStatusAndMessage(AnnouncementSaveStatus status, int code, string message)
        {
            _repository.Status = status;

            var result = await Service().DeleteAnnouncementAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteAnnouncementAsync_UnexpectedCode_ReturnsDeleteFailed()
        {
            _repository.Status = AnnouncementSaveStatus.TitleExists;

            var result = await Service().DeleteAnnouncementAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteAnnouncementAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteAnnouncementAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteAnnouncementAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteAnnouncementAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
