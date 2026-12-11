namespace CatholicConnect.Report.API.Tests.Controllers.CertificateDesigner
{
    /// <summary>
    /// Tests for <see cref="CertificateDesignerController"/>: the class needs a token and keeps the DevExpress designer route; every designer request is refused before
    /// it runs without Read/Write on Report Settings; GetDesignerModel answers the service's refusal (no such parish template) without building a model, and otherwise
    /// builds the model of the URL with data sources and parameters locked.
    /// </summary>
    public class CertificateDesignerControllerTests
    {
        private readonly FakeDesignerReportService _service = new();

        private readonly RecordingProxy _builder = RecordingProxy.Create<IReportDesignerModelBuilder>();

        private CertificateDesignerController Controller()
        {
            return new CertificateDesignerController(RecordingProxy.Create<IReportDesignerMvcControllerService>().As<IReportDesignerMvcControllerService>(), _service);
        }

        [Fact]
        public void Class_RequiresATokenAndKeepsTheDesignerRoute()
        {
            Assert.NotNull(typeof(CertificateDesignerController).GetCustomAttribute<AuthorizeAttribute>(true));
            Assert.Equal(PrintCatalog.DesignerUri, typeof(CertificateDesignerController).GetCustomAttribute<RouteAttribute>(true)?.Template);
        }

        [Fact]
        public void GetDesignerModel_IsAPostOfTheDesigner()
        {
            var post = typeof(CertificateDesignerController).GetMethod(nameof(CertificateDesignerController.GetDesignerModel))!.GetCustomAttribute<HttpPostAttribute>();

            Assert.NotNull(post);
            Assert.Equal("[action]", post.Template);
        }

        [Fact]
        public async Task OnActionExecutionAsync_NoDesignerRight_RefusesEveryDesignerRequestWithoutRunningIt()
        {
            _service.Access = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            var context = ExecutingContext();
            bool ran = false;

            await Controller().OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            var refusal = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.False(ran);
        }

        [Fact]
        public async Task OnActionExecutionAsync_DesignerRight_RunsTheRequest()
        {
            var context = ExecutingContext();
            bool ran = false;

            await Controller().OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.Null(context.Result);
            Assert.True(ran);
        }

        [Fact]
        public async Task GetDesignerModel_NoSuchTemplate_ReturnsNotFoundWithoutBuilding()
        {
            _service.Template = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ReportMessages.CertificateTemplateNotFound };

            var result = await Controller().GetDesignerModel("BaptismCertificate?template=Custom999", _builder.As<IReportDesignerModelBuilder>());

            var refusal = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status404NotFound, refusal.StatusCode);
            Assert.Equal(ReportMessages.CertificateTemplateNotFound, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Empty(_builder.Calls);
        }

        [Fact]
        public async Task GetDesignerModel_Allowed_ReadsTheTemplateAndReturnsTheBuiltModel()
        {
            var result = await Controller().GetDesignerModel("MatrimonyCertificate?template=Custom100001", _builder.As<IReportDesignerModelBuilder>());

            var content = Assert.IsType<ContentResult>(result);
            Assert.Equal(RecordingProxy.ModelJson, content.Content);
            Assert.NotNull(_service.ReceivedLayoutQuery);
            Assert.Equal(4, _service.ReceivedLayoutQuery.SacramentType);
            Assert.Equal("Custom100001", _service.ReceivedLayoutQuery.Code);
            Assert.Contains("Report:MatrimonyCertificate?template=Custom100001", _builder.Calls);
            Assert.Contains("AllowMDI:False", _builder.Calls);
            Assert.Contains("IsCustomSqlDisabled:True", _builder.Calls);
            Assert.Contains(nameof(IReportDesignerModelBuilder.DataSourceSettings), _builder.Calls);
            Assert.Contains(nameof(IReportDesignerModelBuilder.WizardSettings), _builder.Calls);
            Assert.Contains(nameof(IReportDesignerModelBuilder.ParameterEditingSettings), _builder.Calls);
        }

        /// <summary>The context of a designer request about to run (any action: the check does not depend on it).</summary>
        /// <returns>The context.</returns>
        private ActionExecutingContext ExecutingContext()
        {
            var actionContext = new ActionContext(new DefaultHttpContext(), new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
            return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), Controller());
        }

        /// <summary>
        /// A report service whose designer gate and template read answer configured values (success by default) and record the template query.
        /// </summary>
        private sealed class FakeDesignerReportService: IReportService
        {
            /// <summary>Gets or sets the answer of the designer gate.</summary>
            public ResultArgs Access { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

            /// <summary>Gets or sets the answer of the template read.</summary>
            public ResultArgs Template { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new CertificateTemplateLayoutResult { Id = 100001, Code = "Custom100001" } };

            /// <summary>Gets the query of the last template read, or null when it was not called.</summary>
            public CertificateLayoutQueryDTO? ReceivedLayoutQuery { get; private set; }

            /// <summary>Answers <see cref="Access"/>.</summary>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetCertificateDesignerAccessAsync()
            {
                return Task.FromResult(Access);
            }

            /// <summary>Records the query and answers <see cref="Template"/>.</summary>
            /// <param name="query">The sacrament and the template code.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
            {
                ReceivedLayoutQuery = query;
                return Task.FromResult(Template);
            }

            /// <summary>Not used by the controller.</summary>
            /// <param name="input">The layout.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the controller.</summary>
            /// <param name="query">The entry.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the controller.</summary>
            /// <param name="query">The entry.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the controller.</summary>
            /// <param name="query">The entry.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> GetHolyCommunionCertificateReportAsync(CertificateReportQueryDTO query)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the controller.</summary>
            /// <param name="query">The entry.</param>
            /// <returns>Never returns.</returns>
            public Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the designer controller.</summary>
            /// <param name="query">The ticket and the kind.</param>
            /// <returns>Never returns.</returns>
            /// <exception cref="NotSupportedException">Always.</exception>
            public Task<ResultArgs> GetTicketCertificateReportAsync(CertificateTicketQueryDTO query)
            {
                throw new NotSupportedException();
            }
        }
    }

    /// <summary>
    /// A stand-in for a DevExpress interface (the designer model builder, the designer controller service): it records each call as "Name" or "Name:argument" for a
    /// single text or flag argument, returns itself for a fluent builder call, <see cref="ModelJson"/> for a JSON model, and the default value otherwise.
    /// </summary>
    public class RecordingProxy: DispatchProxy
    {
        /// <summary>The JSON model the stand-in builder returns.</summary>
        public const string ModelJson = "{\"model\":true}";

        /// <summary>Gets the calls received, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Creates a stand-in for an interface.</summary>
        /// <typeparam name="T">The interface.</typeparam>
        /// <returns>The stand-in.</returns>
        public static RecordingProxy Create<T>() where T : class
        {
            return (RecordingProxy)(object)Create<T, RecordingProxy>();
        }

        /// <summary>Gives the stand-in as the interface it was created for.</summary>
        /// <typeparam name="T">The interface.</typeparam>
        /// <returns>The stand-in.</returns>
        public T As<T>() where T : class
        {
            return (T)(object)this;
        }

        /// <summary>Records a call and answers it.</summary>
        /// <param name="targetMethod">The interface method called.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The stand-in, the JSON model, or the default value of the return type.</returns>
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            ArgumentNullException.ThrowIfNull(targetMethod);
            ArgumentNullException.ThrowIfNull(args);
            Calls.Add(args is [string or bool] ? $"{targetMethod.Name}:{args[0]}" : targetMethod.Name);
            if (targetMethod.ReturnType.IsInstanceOfType(this))
            {
                return this;
            }

            if (targetMethod.ReturnType == typeof(Task<string>))
            {
                return Task.FromResult(ModelJson);
            }

            return targetMethod.ReturnType.IsValueType ? Activator.CreateInstance(targetMethod.ReturnType) : null;
        }
    }
}
