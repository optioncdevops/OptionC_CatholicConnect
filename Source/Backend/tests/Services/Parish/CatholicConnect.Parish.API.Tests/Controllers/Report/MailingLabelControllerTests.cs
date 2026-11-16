namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="MailingLabelController"/>: the class needs a token and the right on feature 71; GetMailingLabels is a GET with the query from the query
    /// string, calls the service once with that query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MailingLabelControllerTests
    {
        private readonly FakeMailingLabelService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MailingLabelController Create()
        {
            return new MailingLabelController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Mailing Labels right; the one action is a GET with a query-string query.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            var controller = typeof(MailingLabelController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MailingLabels, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(71, (int)ParishFeature.MailingLabels);
            Assert.Equal([nameof(MailingLabelController.GetMailingLabels)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(MailingLabelController.GetMailingLabels)));
            Assert.NotNull(controller.GetMethod(nameof(MailingLabelController.GetMailingLabels))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The action calls the service once with the query and maps its status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetMailingLabels_CallsTheServiceAndMapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var query = new MailingLabelQueryDTO { Target = MailingLabelTarget.Clergy, Format = MailingLabelFormat.NameOnly };

            var result = await Create().GetMailingLabels(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Equal(1, _service.Calls);
            Assert.Same(query, _service.LastQuery);
        }
    }

    /// <summary>
    /// Hand-written fake of IMailingLabelService: answers with the configured ResultArgs and records the query.
    /// </summary>
    public sealed class FakeMailingLabelService: IMailingLabelService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query received.</summary>
        public MailingLabelQueryDTO? LastQuery { get; private set; }

        /// <summary>Records the call.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMailingLabelsAsync(MailingLabelQueryDTO query)
        {
            Calls++;
            LastQuery = query;
            return Task.FromResult(Answer);
        }
    }
}
