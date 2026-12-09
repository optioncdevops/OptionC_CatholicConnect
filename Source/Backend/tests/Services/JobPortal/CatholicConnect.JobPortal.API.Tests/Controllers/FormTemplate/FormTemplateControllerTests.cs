namespace CatholicConnect.JobPortal.API.Tests.Controllers.FormTemplate
{
    /// <summary>
    /// Hand-written fake of IFormTemplateService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFormTemplateService: IFormTemplateService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetFormTemplatesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormTemplatesAsync(FormTemplateQueryDTO query)
        {
            return Record(nameof(GetFormTemplatesAsync), query);
        }

        /// <summary>Records GetFormTemplateAsync.</summary>
        /// <param name="id">The template id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormTemplateAsync(int id)
        {
            return Record(nameof(GetFormTemplateAsync), id);
        }

        /// <summary>Records SaveFormTemplateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveFormTemplateAsync(FormTemplateDTO input)
        {
            return Record(nameof(SaveFormTemplateAsync), input);
        }

        /// <summary>Records UpdateFormTemplateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateFormTemplateAsync(FormTemplateUpdateDTO input)
        {
            return Record(nameof(UpdateFormTemplateAsync), input);
        }

        /// <summary>Records DeleteFormTemplateAsync.</summary>
        /// <param name="id">The template id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteFormTemplateAsync(int id)
        {
            return Record(nameof(DeleteFormTemplateAsync), id);
        }

        /// <summary>Records a call and answers the configured result.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="FormTemplateController"/>: the class needs a token and a current Poster; every action has its verb and catalog name, calls the
    /// service once with its argument and maps the service status to the HTTP answer.
    /// </summary>
    public class FormTemplateControllerTests
    {
        private readonly FakeFormTemplateService _service = new();

        /// <summary>Runs one action of the controller with a fixed argument.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The action result and the argument passed.</returns>
        private async Task<(IActionResult Result, object? Argument)> RunAsync(string action)
        {
            var controller = new FormTemplateController(_service);
            object argument = action switch
            {
                nameof(FormTemplateController.GetFormTemplates) => new FormTemplateQueryDTO(),
                nameof(FormTemplateController.SaveFormTemplate) => new FormTemplateDTO { Name = "Choir roles" },
                nameof(FormTemplateController.UpdateFormTemplate) => new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles" },
                _ => 4
            };
            var result = action switch
            {
                nameof(FormTemplateController.GetFormTemplates) => await controller.GetFormTemplates((FormTemplateQueryDTO)argument),
                nameof(FormTemplateController.GetFormTemplate) => await controller.GetFormTemplate(4),
                nameof(FormTemplateController.SaveFormTemplate) => await controller.SaveFormTemplate((FormTemplateDTO)argument),
                nameof(FormTemplateController.UpdateFormTemplate) => await controller.UpdateFormTemplate((FormTemplateUpdateDTO)argument),
                nameof(FormTemplateController.DeleteFormTemplate) => await controller.DeleteFormTemplate(4),
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
            return (result, argument);
        }

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(FormTemplateController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(FormTemplateController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(FormTemplateController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(FormTemplateController.GetFormTemplates), ApiActionName.JobPortal.GetFormTemplates, "GET")]
        [InlineData(nameof(FormTemplateController.GetFormTemplate), ApiActionName.JobPortal.GetFormTemplate, "GET")]
        [InlineData(nameof(FormTemplateController.SaveFormTemplate), ApiActionName.JobPortal.SaveFormTemplate, "POST")]
        [InlineData(nameof(FormTemplateController.UpdateFormTemplate), ApiActionName.JobPortal.UpdateFormTemplate, "PUT")]
        [InlineData(nameof(FormTemplateController.DeleteFormTemplate), ApiActionName.JobPortal.DeleteFormTemplate, "DELETE")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(FormTemplateController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(FormTemplateController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(FormTemplateController.GetFormTemplates), nameof(IFormTemplateService.GetFormTemplatesAsync))]
        [InlineData(nameof(FormTemplateController.GetFormTemplate), nameof(IFormTemplateService.GetFormTemplateAsync))]
        [InlineData(nameof(FormTemplateController.SaveFormTemplate), nameof(IFormTemplateService.SaveFormTemplateAsync))]
        [InlineData(nameof(FormTemplateController.UpdateFormTemplate), nameof(IFormTemplateService.UpdateFormTemplateAsync))]
        [InlineData(nameof(FormTemplateController.DeleteFormTemplate), nameof(IFormTemplateService.DeleteFormTemplateAsync))]
        public async Task Action_CallsTheServiceOnceWithItsArgumentAndReturnsOk(string action, string serviceMethod)
        {
            var (result, argument) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([serviceMethod], _service.Calls);
            if (argument is int id)
            {
                Assert.Equal(id, _service.LastArgument);
            }
            else
            {
                Assert.Same(argument, _service.LastArgument);
            }
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveFormTemplate_ServiceStatus_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await new FormTemplateController(_service).SaveFormTemplate(new FormTemplateDTO { Name = "Choir roles" });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateFormTemplate_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.FormTemplateNameTaken };

            var result = await new FormTemplateController(_service).UpdateFormTemplate(new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles" });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(FormTemplateController.SaveFormTemplate))]
        [InlineData(nameof(FormTemplateController.UpdateFormTemplate))]
        public void BodyAction_LimitsTheRequestSize(string action)
        {
            var limit = Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(FormTemplateController), action));

            Assert.Equal(FormLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)limit).MaxRequestBodySize);
        }

        [Theory]
        [InlineData(nameof(FormTemplateController.GetFormTemplate))]
        [InlineData(nameof(FormTemplateController.DeleteFormTemplate))]
        public async Task IdAction_ServiceAnswersNotFound_Returns404(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.FormTemplateNotFound };

            var (result, _) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
