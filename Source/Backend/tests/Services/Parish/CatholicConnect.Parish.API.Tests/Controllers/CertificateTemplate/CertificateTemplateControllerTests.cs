namespace CatholicConnect.Parish.API.Tests.Controllers.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateController"/>: the class needs a token; the list and the save need the Report Settings right and the read of the
    /// selected codes needs none (the certificate pages of users without that right read it); each action has its verb, the save reads its body as JSON,
    /// the request carries no parish or audit value, and each action calls its service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CertificateTemplateControllerTests
    {
        private readonly FakeCertificateTemplateService _service = new();

        private CertificateTemplateController Controller()
        {
            return new CertificateTemplateController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndNoRightOfItsOwn()
        {
            Assert.NotNull(typeof(CertificateTemplateController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(CertificateTemplateController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Theory]
        [InlineData(nameof(CertificateTemplateController.GetCertificateTemplates))]
        [InlineData(nameof(CertificateTemplateController.SaveCertificateTemplate))]
        public void SettingsActions_RequireTheReportSettingsRight(string action)
        {
            var access = typeof(CertificateTemplateController).GetMethod(action)!.GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(access);
            Assert.Equal(ParishFeature.ReportSettings, access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Fact]
        public void GetSelectedCertificateTemplates_NeedsNoFeatureRight()
        {
            Assert.Null(typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.GetSelectedCertificateTemplates))!.GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetSelectedCertificateTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.SaveCertificateTemplate)));
        }

        [Fact]
        public void SaveCertificateTemplate_ReadsItsBodyAsJson()
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.SaveCertificateTemplate))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public void Request_DoesNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(CertificateTemplateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }

        [Fact]
        public async Task GetCertificateTemplates_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCertificateTemplates();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.GetTemplatesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSelectedCertificateTemplates_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetSelectedCertificateTemplates();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.GetSelectedTemplatesAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 };

            var result = await Controller().SaveCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.SaveTemplateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().SaveCertificateTemplate(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
