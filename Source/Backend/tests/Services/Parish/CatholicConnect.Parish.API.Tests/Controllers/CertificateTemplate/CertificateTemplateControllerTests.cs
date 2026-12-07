namespace CatholicConnect.Parish.API.Tests.Controllers.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateController"/>: the class needs a token; the Report Settings actions (list, create, save, rename, delete) need the
    /// Report Settings right and the template choices of the certificate pages need none; each action has its verb, a body is read as JSON, the request carries
    /// no parish or audit value, and each action calls its service method once and maps the status of the ResultArgs to the HTTP answer.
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
        [InlineData(nameof(CertificateTemplateController.CreateCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.SaveCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.UpdateCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.DeleteCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.GetCertificateTemplateBanner))]
        [InlineData(nameof(CertificateTemplateController.UploadCertificateTemplateBanner))]
        [InlineData(nameof(CertificateTemplateController.RemoveCertificateTemplateBanner))]
        public void SettingsActions_RequireTheReportSettingsRight(string action)
        {
            var access = typeof(CertificateTemplateController).GetMethod(action)!.GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(access);
            Assert.Equal(ParishFeature.ReportSettings, access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Fact]
        public void GetCertificateTemplateOptions_NeedsNoFeatureRight()
        {
            Assert.Null(typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.GetCertificateTemplateOptions))!.GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplateOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.CreateCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.SaveCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.UpdateCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.DeleteCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplateBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.UploadCertificateTemplateBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.RemoveCertificateTemplateBanner)));
        }

        [Fact]
        public void UploadCertificateTemplateBanner_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.UploadCertificateTemplateBanner))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void BannerRequest_DoesNotCarryAParishAUserOrAStoredFileName()
        {
            string[] names = [.. typeof(CertificateTemplateBannerDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("BannerFileName", names);
        }

        [Fact]
        public async Task GetCertificateTemplateBanner_ServiceReturnsAFile_ReturnsTheImageFileAndPassesTheId()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetCertificateTemplateBanner(100001);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(ICertificateTemplateService.GetBannerAsync)], _service.Calls);
            Assert.Equal(100001, _service.LastArgument);
        }

        [Fact]
        public async Task GetCertificateTemplateBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCertificateTemplateBanner(100001);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadCertificateTemplateBanner_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new CertificateTemplateBannerDTO { Id = 100001 };

            var result = await Controller().UploadCertificateTemplateBanner(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.UploadBannerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UploadCertificateTemplateBanner_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().UploadCertificateTemplateBanner(new CertificateTemplateBannerDTO { Id = 100001 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RemoveCertificateTemplateBanner_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().RemoveCertificateTemplateBanner(100001);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.RemoveBannerAsync)], _service.Calls);
            Assert.Equal(100001, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task RemoveCertificateTemplateBanner_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteFailed };

            var result = await Controller().RemoveCertificateTemplateBanner(100001);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(CertificateTemplateController.CreateCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.SaveCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.UpdateCertificateTemplate))]
        public void BodyActions_ReadTheirBodyAsJson(string action)
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public void DeleteCertificateTemplate_ReadsTheIdFromTheQuery()
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(nameof(CertificateTemplateController.DeleteCertificateTemplate))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>());
        }

        [Theory]
        [InlineData(typeof(CertificateTemplateDTO))]
        [InlineData(typeof(CertificateTemplateCreateDTO))]
        [InlineData(typeof(CertificateTemplateUpdateDTO))]
        public void Request_DoesNotCarryAParishOrAnAuditValue(Type dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            string[] names = [.. dto.GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("Layout", names);
        }

        [Fact]
        public async Task GetCertificateTemplates_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCertificateTemplates();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.GetTemplatesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetCertificateTemplateOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCertificateTemplateOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.GetTemplateOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task CreateCertificateTemplate_ServiceCreates_ReturnsCreatedAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 5 };

            var result = await Controller().CreateCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.CreateTemplateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CreateCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().CreateCertificateTemplate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(http, ActionResults.StatusOf(result));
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

        [Fact]
        public async Task UpdateCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" };

            var result = await Controller().UpdateCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.UpdateTemplateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().UpdateCertificateTemplate(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().DeleteCertificateTemplate(100001);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.DeleteTemplateAsync)], _service.Calls);
            Assert.Equal(100001, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteCertificateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteFailed };

            var result = await Controller().DeleteCertificateTemplate(100001);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
