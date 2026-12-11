namespace CatholicConnect.JobPortal.API.Tests.Controllers.Notice
{
    /// <summary>
    /// Hand-written fake of INoticeService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeNoticeService: INoticeService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetNoticesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNoticesAsync(NoticeQueryDTO query)
        {
            Calls.Add(nameof(GetNoticesAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetUnreadNoticeCountAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUnreadNoticeCountAsync()
        {
            Calls.Add(nameof(GetUnreadNoticeCountAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records MarkNoticeReadAsync.</summary>
        /// <param name="id">The notice id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkNoticeReadAsync(long id)
        {
            Calls.Add(nameof(MarkNoticeReadAsync));
            LastArgument = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records MarkAllNoticesReadAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkAllNoticesReadAsync()
        {
            Calls.Add(nameof(MarkAllNoticesReadAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="NoticeController"/> (PHASE.md D5-11): the class needs a token but no role filter (posters and seekers alike); each action has its verb
    /// and name, passes its argument and maps the service status (401, 404).
    /// </summary>
    public class NoticeControllerTests
    {
        private readonly FakeNoticeService _service = new();

        [Fact]
        public void Controller_RequiresATokenOnly()
        {
            Assert.NotNull(typeof(NoticeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(NoticeController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.Null(typeof(NoticeController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(NoticeController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(NoticeController.GetNotices), HiringActionName.GetNotices, "GET")]
        [InlineData(nameof(NoticeController.GetUnreadNoticeCount), HiringActionName.GetUnreadNoticeCount, "GET")]
        [InlineData(nameof(NoticeController.MarkNoticeRead), HiringActionName.MarkNoticeRead, "PUT")]
        [InlineData(nameof(NoticeController.MarkAllNoticesRead), HiringActionName.MarkAllNoticesRead, "PUT")]
        public void Action_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(NoticeController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(NoticeController), action)).Name);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_Return200AndPassTheArgument()
        {
            var controller = new NoticeController(_service);
            var query = new NoticeQueryDTO { UnreadOnly = true };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetNotices(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetUnreadNoticeCount()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.MarkNoticeRead(12)));
            Assert.Equal(12L, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.MarkAllNoticesRead()));
            Assert.Equal(4, _service.Calls.Count);
        }

        [Fact]
        public async Task Actions_ServiceRefuses_ReturnTheMatchingStatus()
        {
            var controller = new NoticeController(_service);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = JobPortalMessages.SessionEnded };
            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(await controller.GetUnreadNoticeCount()));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.NoticeNotFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.MarkNoticeRead(12)));
        }
    }
}
