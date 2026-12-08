namespace CatholicConnect.JobPortal.API.Tests.Controllers.Application
{
    /// <summary>
    /// Hand-written fake of IApplicationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeApplicationService: IApplicationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetApplyFormAsync.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplyFormAsync(int jobId)
        {
            return Record(nameof(GetApplyFormAsync), jobId);
        }

        /// <summary>Records GetMyApplicationsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyApplicationsAsync(MyApplicationsQueryDTO query)
        {
            return Record(nameof(GetMyApplicationsAsync), query);
        }

        /// <summary>Records GetMyApplicationAsync.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyApplicationAsync(int id)
        {
            return Record(nameof(GetMyApplicationAsync), id);
        }

        /// <summary>Records ApplyAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApplyAsync(ApplyDTO input)
        {
            return Record(nameof(ApplyAsync), input);
        }

        /// <summary>Records OpenExternalLinkAsync.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> OpenExternalLinkAsync(int jobId)
        {
            return Record(nameof(OpenExternalLinkAsync), jobId);
        }

        /// <summary>Records MarkExternalAppliedAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkExternalAppliedAsync(MarkExternalAppliedDTO input)
        {
            return Record(nameof(MarkExternalAppliedAsync), input);
        }

        /// <summary>Records WithdrawApplicationAsync.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> WithdrawApplicationAsync(int id)
        {
            return Record(nameof(WithdrawApplicationAsync), id);
        }

        /// <summary>Records GetApplicationMessagesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicationMessagesAsync(MessageQueryDTO query)
        {
            return Record(nameof(GetApplicationMessagesAsync), query);
        }

        /// <summary>Records SendApplicationMessageAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendApplicationMessageAsync(MessageDTO input)
        {
            return Record(nameof(SendApplicationMessageAsync), input);
        }

        /// <summary>Records AcceptInterviewAsync.</summary>
        /// <param name="id">The interview id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AcceptInterviewAsync(int id)
        {
            return Record(nameof(AcceptInterviewAsync), id);
        }

        /// <summary>Records AskAnotherTimeAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AskAnotherTimeAsync(InterviewAnswerDTO input)
        {
            return Record(nameof(AskAnotherTimeAsync), input);
        }

        /// <summary>Records one call with its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object input)
        {
            Calls.Add(name);
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="ApplicationController"/> (PHASE.md D4-8 to D4-11): the class needs a token and a current Job Seeker; each action has its verb and
    /// catalog name; Apply limits the request and the multipart body to 50 MB and MarkExternalApplied its body; each action passes its argument and maps the
    /// service status (201, 404, 409, 413, 415, 422).
    /// </summary>
    public class ApplicationControllerTests
    {
        private readonly FakeApplicationService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(ApplicationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(ApplicationController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(ApplicationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(ApplicationController.GetApplyForm), ApiActionName.JobPortal.GetApplyForm, "GET")]
        [InlineData(nameof(ApplicationController.GetMyApplications), ApiActionName.JobPortal.GetMyApplications, "GET")]
        [InlineData(nameof(ApplicationController.GetMyApplication), ApiActionName.JobPortal.GetMyApplication, "GET")]
        [InlineData(nameof(ApplicationController.Apply), ApiActionName.JobPortal.Apply, "POST")]
        [InlineData(nameof(ApplicationController.OpenExternalLink), ApiActionName.JobPortal.OpenExternalLink, "POST")]
        [InlineData(nameof(ApplicationController.MarkExternalApplied), ApiActionName.JobPortal.MarkExternalApplied, "PUT")]
        [InlineData(nameof(ApplicationController.WithdrawApplication), ApiActionName.JobPortal.WithdrawApplication, "PUT")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ApplicationController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ApplicationController), action)).Name);
        }

        [Fact]
        public void Apply_LimitsTheRequestAndTheMultipartBody()
        {
            Assert.Equal(ApplicationLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ApplicationController), nameof(ApplicationController.Apply)))).MaxRequestBodySize);
            Assert.Equal(ApplicationLimits.RequestMaxBytes, Assert.Single(ActionResults.AttributesOf<RequestFormLimitsAttribute>(typeof(ApplicationController), nameof(ApplicationController.Apply))).MultipartBodyLengthLimit);
            Assert.Equal(ApplicationLimits.MarkRequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ApplicationController), nameof(ApplicationController.MarkExternalApplied)))).MaxRequestBodySize);
        }

        [Fact]
        public async Task Apply_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = JobPortalMessages.ApplicationSent };
            var input = new ApplyDTO { JobId = 3 };

            var result = await new ApplicationController(_service).Apply(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.PayloadTooLarge, StatusCodes.Status413PayloadTooLarge)]
        [InlineData(ErrorCodes.UnsupportedMediaType, StatusCodes.Status415UnsupportedMediaType)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Apply_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.ApplyAnswersInvalid };

            Assert.Equal(expected, ActionResults.StatusOf(await new ApplicationController(_service).Apply(new ApplyDTO())));
        }

        [Fact]
        public async Task OtherActions_ServiceSucceeds_ReturnOkAndPassTheArgument()
        {
            var controller = new ApplicationController(_service);
            var query = new MyApplicationsQueryDTO { Status = 1 };
            var mark = new MarkExternalAppliedDTO { JobId = 8, Applied = true };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplyForm(3)));
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetMyApplications(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetMyApplication(6)));
            Assert.Equal(6, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.OpenExternalLink(8)));
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.MarkExternalApplied(mark)));
            Assert.Same(mark, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.WithdrawApplication(6)));
            Assert.Equal(6, _service.LastArgument);
            Assert.Equal(6, _service.Calls.Count);
        }

        [Fact]
        public async Task WithdrawAndMark_ServiceRefuses_Return409And404()
        {
            var controller = new ApplicationController(_service);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = JobPortalMessages.ApplicationNotWithdrawable };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await controller.WithdrawApplication(6)));
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await controller.MarkExternalApplied(new MarkExternalAppliedDTO { JobId = 8 })));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.ApplicationNotFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetMyApplication(6)));
        }

        [Theory]
        [InlineData(nameof(ApplicationController.GetApplicationMessages), HiringActionName.GetApplicationMessages, "GET")]
        [InlineData(nameof(ApplicationController.SendApplicationMessage), HiringActionName.SendApplicationMessage, "POST")]
        [InlineData(nameof(ApplicationController.AcceptInterview), HiringActionName.AcceptInterview, "PUT")]
        [InlineData(nameof(ApplicationController.AskAnotherTime), HiringActionName.AskAnotherTime, "PUT")]
        public void HiringAction_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ApplicationController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ApplicationController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(ApplicationController.SendApplicationMessage))]
        [InlineData(nameof(ApplicationController.AskAnotherTime))]
        public void HiringWrites_LimitTheBodyTo16Kb(string action)
        {
            Assert.Equal(HiringLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ApplicationController), action))).MaxRequestBodySize);
        }

        [Fact]
        public async Task HiringActions_PassTheArgumentAndMapTheStatus()
        {
            var controller = new ApplicationController(_service);
            var query = new MessageQueryDTO { ApplicationId = 6 };
            var message = new MessageDTO { ApplicationId = 6, Body = "Hello" };
            var answer = new InterviewAnswerDTO { InterviewId = 4, Note = "Mornings" };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicationMessages(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.AcceptInterview(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.AskAnotherTime(answer)));
            Assert.Same(answer, _service.LastArgument);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = JobPortalMessages.MessageSent };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.SendApplicationMessage(message)));
            Assert.Same(message, _service.LastArgument);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = JobPortalMessages.InterviewNotAnswerable };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await controller.AcceptInterview(4)));
        }
    }
}
