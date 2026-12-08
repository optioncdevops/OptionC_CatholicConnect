namespace CatholicConnect.JobPortal.API.Tests.Controllers.Applicant
{
    /// <summary>
    /// Hand-written fake of IApplicantService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeApplicantService: IApplicantService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetApplicantCountsAsync.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantCountsAsync(int jobId)
        {
            return Record(nameof(GetApplicantCountsAsync), jobId);
        }

        /// <summary>Records GetApplicantsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantsAsync(ApplicantQueryDTO query)
        {
            return Record(nameof(GetApplicantsAsync), query);
        }

        /// <summary>Records GetApplicantAsync.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantAsync(int id)
        {
            return Record(nameof(GetApplicantAsync), id);
        }

        /// <summary>Records GetApplicantFileAsync.</summary>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantFileAsync(int applicationId, int fileId)
        {
            return Record(nameof(GetApplicantFileAsync), (applicationId, fileId));
        }

        /// <summary>Records GetApplicantMessagesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantMessagesAsync(MessageQueryDTO query)
        {
            return Record(nameof(GetApplicantMessagesAsync), query);
        }

        /// <summary>Records AddApplicantNoteAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddApplicantNoteAsync(ApplicantNoteDTO input)
        {
            return Record(nameof(AddApplicantNoteAsync), input);
        }

        /// <summary>Records SendApplicantMessageAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendApplicantMessageAsync(MessageDTO input)
        {
            return Record(nameof(SendApplicantMessageAsync), input);
        }

        /// <summary>Records ProposeInterviewAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ProposeInterviewAsync(InterviewDTO input)
        {
            return Record(nameof(ProposeInterviewAsync), input);
        }

        /// <summary>Records ChangeApplicantStatusAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeApplicantStatusAsync(ApplicantStatusDTO input)
        {
            return Record(nameof(ChangeApplicantStatusAsync), input);
        }

        /// <summary>Records CancelInterviewAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelInterviewAsync(InterviewCancelDTO input)
        {
            return Record(nameof(CancelInterviewAsync), input);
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
    /// Tests for <see cref="ApplicantController"/> (PHASE.md D5-1 to D5-13): the class needs a token and a current Poster; each action has its verb and name; the
    /// JSON writes limit the body to 16 KB; each action passes its argument and maps the service status (201, 404, 409, 422, 429); the file answers as an
    /// attachment with nosniff.
    /// </summary>
    public class ApplicantControllerTests
    {
        private readonly FakeApplicantService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(ApplicantController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(ApplicantController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.Null(typeof(ApplicantController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(ApplicantController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(ApplicantController.GetApplicantCounts), HiringActionName.GetApplicantCounts, "GET")]
        [InlineData(nameof(ApplicantController.GetApplicants), HiringActionName.GetApplicants, "GET")]
        [InlineData(nameof(ApplicantController.GetApplicant), HiringActionName.GetApplicant, "GET")]
        [InlineData(nameof(ApplicantController.GetApplicantFile), HiringActionName.GetApplicantFile, "GET")]
        [InlineData(nameof(ApplicantController.GetApplicantMessages), HiringActionName.GetApplicantMessages, "GET")]
        [InlineData(nameof(ApplicantController.AddApplicantNote), HiringActionName.AddApplicantNote, "POST")]
        [InlineData(nameof(ApplicantController.SendApplicantMessage), HiringActionName.SendApplicantMessage, "POST")]
        [InlineData(nameof(ApplicantController.ProposeInterview), HiringActionName.ProposeInterview, "POST")]
        [InlineData(nameof(ApplicantController.ChangeApplicantStatus), HiringActionName.ChangeApplicantStatus, "PUT")]
        [InlineData(nameof(ApplicantController.CancelInterview), HiringActionName.CancelInterview, "PUT")]
        public void Action_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ApplicantController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ApplicantController), action)).Name);
            Assert.Equal(action, name);
        }

        [Theory]
        [InlineData(nameof(ApplicantController.AddApplicantNote))]
        [InlineData(nameof(ApplicantController.SendApplicantMessage))]
        [InlineData(nameof(ApplicantController.ProposeInterview))]
        [InlineData(nameof(ApplicantController.ChangeApplicantStatus))]
        [InlineData(nameof(ApplicantController.CancelInterview))]
        public void JsonWrites_LimitTheBodyTo16Kb(string action)
        {
            Assert.Equal(HiringLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ApplicantController), action))).MaxRequestBodySize);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_ReturnTheStatusAndPassTheArgument()
        {
            var controller = new ApplicantController(_service);
            var query = new ApplicantQueryDTO { JobId = 3 };
            var messages = new MessageQueryDTO { ApplicationId = 9 };
            var note = new ApplicantNoteDTO { ApplicationId = 9, Note = "Good" };
            var message = new MessageDTO { ApplicationId = 9, Body = "Hello" };
            var interview = new InterviewDTO { ApplicationId = 9 };
            var status = new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 2 };
            var cancel = new InterviewCancelDTO { InterviewId = 4 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicantCounts(3)));
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicants(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicant(9)));
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicantMessages(messages)));
            Assert.Same(messages, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ChangeApplicantStatus(status)));
            Assert.Same(status, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.CancelInterview(cancel)));
            Assert.Same(cancel, _service.LastArgument);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = JobPortalMessages.NoteAdded };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.AddApplicantNote(note)));
            Assert.Same(note, _service.LastArgument);
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.SendApplicantMessage(message)));
            Assert.Same(message, _service.LastArgument);
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.ProposeInterview(interview)));
            Assert.Same(interview, _service.LastArgument);
            Assert.Equal(9, _service.Calls.Count);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Writes_ServiceRefuses_ReturnTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.ApplicationChanged };
            var controller = new ApplicantController(_service);

            Assert.Equal(expected, ActionResults.StatusOf(await controller.ChangeApplicantStatus(new ApplicantStatusDTO())));
            Assert.Equal(expected, ActionResults.StatusOf(await controller.ProposeInterview(new InterviewDTO())));
        }

        [Fact]
        public async Task GetApplicantFile_Success_AnswersTheFileWithNosniff()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "application/pdf", FileName = "cv.pdf" } };
            var controller = new ApplicantController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var file = Assert.IsType<FileContentResult>(await controller.GetApplicantFile(9, 5));

            Assert.Equal(("application/pdf", "cv.pdf"), (file.ContentType, file.FileDownloadName));
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal((9, 5), _service.LastArgument);
        }

        [Fact]
        public async Task GetApplicantFile_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.FileNotFound };
            var controller = new ApplicantController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetApplicantFile(9, 5)));
        }
    }
}
