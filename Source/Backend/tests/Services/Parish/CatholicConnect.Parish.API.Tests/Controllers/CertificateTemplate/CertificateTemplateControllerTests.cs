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
        [InlineData(nameof(CertificateTemplateController.GetCertificateTemplateImage))]
        [InlineData(nameof(CertificateTemplateController.SaveCustomCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.DeleteCustomCertificateTemplate))]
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
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplateImage)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.SaveCustomCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.DeleteCustomCertificateTemplate)));
        }

        [Fact]
        public void SaveCustomCertificateTemplate_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.SaveCustomCertificateTemplate))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void CustomTemplateRequest_DoesNotCarryAParishAnAuditValueOrAFileName()
        {
            string[] names = [.. typeof(CustomCertificateTemplateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
        }

        [Fact]
        public async Task GetCertificateTemplateImage_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetCertificateTemplateImage(1001);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(ICertificateTemplateService.GetTemplateImageAsync)], _service.Calls);
            Assert.Equal(1001, _service.LastArgument);
        }

        [Fact]
        public async Task GetCertificateTemplateImage_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCertificateTemplateImage(1);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveCustomCertificateTemplate_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 1001 };
            var input = new CustomCertificateTemplateDTO { SacramentType = 1, Name = "Classic" };

            var result = await Controller().SaveCustomCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.AddCustomTemplateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveCustomCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().SaveCustomCertificateTemplate(new CustomCertificateTemplateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteCustomCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().DeleteCustomCertificateTemplate(1001);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.DeleteCustomTemplateAsync)], _service.Calls);
            Assert.Equal(1001, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteCustomCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteFailed };

            var result = await Controller().DeleteCustomCertificateTemplate(1);

            Assert.Equal(http, ActionResults.StatusOf(result));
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
