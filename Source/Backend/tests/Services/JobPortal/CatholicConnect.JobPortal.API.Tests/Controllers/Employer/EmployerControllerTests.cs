namespace CatholicConnect.JobPortal.API.Tests.Controllers.Employer
{
    /// <summary>
    /// Hand-written fake of IEmployerService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeEmployerService: IEmployerService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetEmployerAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEmployerAsync()
        {
            Calls.Add(nameof(GetEmployerAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetEmployerLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEmployerLogoAsync()
        {
            Calls.Add(nameof(GetEmployerLogoAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveEmployerAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveEmployerAsync(EmployerDTO input)
        {
            Calls.Add(nameof(SaveEmployerAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveEmployerLogoAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveEmployerLogoAsync(EmployerLogoDTO input)
        {
            Calls.Add(nameof(SaveEmployerLogoAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteEmployerLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteEmployerLogoAsync()
        {
            Calls.Add(nameof(DeleteEmployerLogoAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="EmployerController"/>: the class needs a token and a current Poster; every action has its verb and catalog name, calls the service
    /// once with its body and maps the service status to the HTTP answer; the logo is answered as a file.
    /// </summary>
    public class EmployerControllerTests
    {
        private readonly FakeEmployerService _service = new();

        /// <summary>Builds the controller with an empty HTTP context (the file answer writes a header).</summary>
        /// <returns>The controller.</returns>
        private EmployerController Controller()
        {
            return new EmployerController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(EmployerController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(EmployerController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(EmployerController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(EmployerController.GetEmployer), ApiActionName.JobPortal.GetEmployer, "GET")]
        [InlineData(nameof(EmployerController.GetEmployerLogo), ApiActionName.JobPortal.GetEmployerLogo, "GET")]
        [InlineData(nameof(EmployerController.SaveEmployer), ApiActionName.JobPortal.SaveEmployer, "POST")]
        [InlineData(nameof(EmployerController.SaveEmployerLogo), ApiActionName.JobPortal.SaveEmployerLogo, "POST")]
        [InlineData(nameof(EmployerController.DeleteEmployerLogo), ApiActionName.JobPortal.DeleteEmployerLogo, "DELETE")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EmployerController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(EmployerController), action)).Name);
        }

        [Fact]
        public async Task GetEmployer_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetEmployer();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEmployerService.GetEmployerAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveEmployer_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new EmployerDTO { About = "<p>About us.</p>", Website = "https://example.org" };

            var result = await Controller().SaveEmployer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEmployerService.SaveEmployerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveEmployerLogo_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new EmployerLogoDTO();

            var result = await Controller().SaveEmployerLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEmployerService.SaveEmployerLogoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteEmployerLogo_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteEmployerLogo();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEmployerService.DeleteEmployerLogoAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetEmployerLogo_ServiceAnswersAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [7, 8], ContentType = "image/webp", FileName = "logo.webp" } };

            var result = await Controller().GetEmployerLogo();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/webp", file.ContentType);
            Assert.Equal([nameof(IEmployerService.GetEmployerLogoAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetEmployerLogo_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.FileNotFound };

            var result = await Controller().GetEmployerLogo();

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveEmployer_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.PosterOnly };

            var result = await Controller().SaveEmployer(new EmployerDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteEmployerLogo_NoLogo_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.FileNotFound };

            var result = await Controller().DeleteEmployerLogo();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
