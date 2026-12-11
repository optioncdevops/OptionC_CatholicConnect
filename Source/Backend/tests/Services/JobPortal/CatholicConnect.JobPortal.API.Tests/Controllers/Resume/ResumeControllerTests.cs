namespace CatholicConnect.JobPortal.API.Tests.Controllers.Resume
{
    /// <summary>
    /// Hand-written fake of IResumeService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeResumeService: IResumeService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetResumesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetResumesAsync()
        {
            Calls.Add(nameof(GetResumesAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetResumeFileAsync.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetResumeFileAsync(int id)
        {
            return Record(nameof(GetResumeFileAsync), id);
        }

        /// <summary>Records UploadResumeAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadResumeAsync(ResumeUploadDTO input)
        {
            return Record(nameof(UploadResumeAsync), input);
        }

        /// <summary>Records RenameResumeAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RenameResumeAsync(ResumeRenameDTO input)
        {
            return Record(nameof(RenameResumeAsync), input);
        }

        /// <summary>Records SetDefaultResumeAsync.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetDefaultResumeAsync(int id)
        {
            return Record(nameof(SetDefaultResumeAsync), id);
        }

        /// <summary>Records DeleteResumeAsync.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteResumeAsync(int id)
        {
            return Record(nameof(DeleteResumeAsync), id);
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
    /// Tests for <see cref="ResumeController"/>: the class needs a token and a current Job Seeker; every action has its verb and catalog name, calls the service
    /// once with its argument and maps the service status to the HTTP answer (201, 404, 409, 413, 415); the download is answered as a file.
    /// </summary>
    public class ResumeControllerTests
    {
        private readonly FakeResumeService _service = new();

        /// <summary>Builds the controller with an empty HTTP context (the file answer writes a header).</summary>
        /// <returns>The controller.</returns>
        private ResumeController Controller()
        {
            return new ResumeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(ResumeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(ResumeController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(ResumeController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(ResumeController.GetResumes), ApiActionName.JobPortal.GetResumes, "GET")]
        [InlineData(nameof(ResumeController.GetResumeFile), ApiActionName.JobPortal.GetResumeFile, "GET")]
        [InlineData(nameof(ResumeController.UploadResume), ApiActionName.JobPortal.UploadResume, "POST")]
        [InlineData(nameof(ResumeController.RenameResume), ApiActionName.JobPortal.RenameResume, "PUT")]
        [InlineData(nameof(ResumeController.SetDefaultResume), ApiActionName.JobPortal.SetDefaultResume, "PUT")]
        [InlineData(nameof(ResumeController.DeleteResume), ApiActionName.JobPortal.DeleteResume, "DELETE")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ResumeController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ResumeController), action)).Name);
        }

        [Fact]
        public void UploadResume_LimitsTheRequestAndTheMultipartBody()
        {
            Assert.Equal(ResumeLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ResumeController), nameof(ResumeController.UploadResume)))).MaxRequestBodySize);
            Assert.Equal(ResumeLimits.RequestMaxBytes, Assert.Single(ActionResults.AttributesOf<RequestFormLimitsAttribute>(typeof(ResumeController), nameof(ResumeController.UploadResume))).MultipartBodyLengthLimit);
        }

        [Fact]
        public void RenameResume_LimitsTheRequestSize()
        {
            Assert.Equal(ResumeLimits.RenameRequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ResumeController), nameof(ResumeController.RenameResume)))).MaxRequestBodySize);
        }

        [Fact]
        public async Task GetResumes_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetResumes();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IResumeService.GetResumesAsync)], _service.Calls);
        }

        [Fact]
        public async Task UploadResume_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new ResumeUploadDTO { Name = "My CV" };

            var result = await Controller().UploadResume(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.PayloadTooLarge, StatusCodes.Status413PayloadTooLarge)]
        [InlineData(ErrorCodes.UnsupportedMediaType, StatusCodes.Status415UnsupportedMediaType)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task UploadResume_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.ResumeLimitReached };

            var result = await Controller().UploadResume(new ResumeUploadDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RenameSetDefaultDelete_ServiceSucceeds_ReturnOkAndPassTheArgument()
        {
            var rename = new ResumeRenameDTO { Id = 4, Name = "CV" };
            var controller = Controller();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.RenameResume(rename)));
            Assert.Same(rename, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SetDefaultResume(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.DeleteResume(5)));
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal([nameof(IResumeService.RenameResumeAsync), nameof(IResumeService.SetDefaultResumeAsync), nameof(IResumeService.DeleteResumeAsync)], _service.Calls);
        }

        [Fact]
        public async Task DeleteResume_OtherAccount_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.ResumeNotFound };

            var result = await Controller().DeleteResume(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetResumeFile_ServiceAnswersAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ResumeLimits.PdfContentType, FileName = "My CV.pdf" } };

            var result = await Controller().GetResumeFile(3);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ResumeLimits.PdfContentType, file.ContentType);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task GetResumeFile_NotTheAccounts_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.ResumeNotFound };

            var result = await Controller().GetResumeFile(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
