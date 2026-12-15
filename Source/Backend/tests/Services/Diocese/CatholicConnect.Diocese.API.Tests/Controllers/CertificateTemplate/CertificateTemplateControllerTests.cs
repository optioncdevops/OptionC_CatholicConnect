namespace CatholicConnect.Diocese.API.Tests.Controllers.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateController"/> of the Diocese API (Report Settings, feature 76): the class is protected by the token and the
    /// ReportSettings right, each action has its verb and binding (the create and edit read a form), each action calls its service method once with the bound
    /// argument and maps the status of the ResultArgs to the HTTP answer, and the banner action answers the file itself.
    /// </summary>
    public class CertificateTemplateControllerTests
    {
        private readonly FakeCertificateTemplateService _service = new();

        private CertificateTemplateController Controller()
        {
            return new CertificateTemplateController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheReportSettingsRight()
        {
            Assert.NotNull(typeof(CertificateTemplateController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReportSettings, typeof(CertificateTemplateController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(76, (int)DioceseFeature.ReportSettings);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.GetCertificateTemplateBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.CreateCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.UpdateCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.SetCertificateTemplateForAllParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.DeleteCertificateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CertificateTemplateController), nameof(CertificateTemplateController.ClearCertificateTemplateForAllParishes)));
        }

        [Theory]
        [InlineData(nameof(CertificateTemplateController.CreateCertificateTemplate))]
        [InlineData(nameof(CertificateTemplateController.UpdateCertificateTemplate))]
        public void CreateAndUpdate_ReadTheirBodyAsAForm(string action)
        {
            var parameter = typeof(CertificateTemplateController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Requests_DoNotCarryADioceseAnAuditValueOrAFileName()
        {
            foreach (var type in new[] { typeof(CertificateTemplateCreateDTO), typeof(CertificateTemplateUpdateDTO), typeof(CertificateTemplateForAllParishesDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("BannerFileName", names);
            }
        }

        [Fact]
        public async Task GetCertificateTemplates_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCertificateTemplates();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateTemplateService.GetTemplatesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetCertificateTemplateBanner_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetCertificateTemplateBanner(5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetCertificateTemplateBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCertificateTemplateBanner(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CreateCertificateTemplate_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours" };

            var result = await Controller().CreateCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task CreateCertificateTemplate_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.CertificateTemplateNameExists };

            var result = await Controller().CreateCertificateTemplate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CertificateTemplateUpdateDTO { Id = 3, Name = "New", RemoveBanner = true };

            var result = await Controller().UpdateCertificateTemplate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal([nameof(ICertificateTemplateService.UpdateTemplateAsync)], _service.Calls);
        }

        [Fact]
        public async Task SetCertificateTemplateForAllParishes_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.CertificateTemplateInvalid };
            var input = new CertificateTemplateForAllParishesDTO { TemplateId = 3 };

            var result = await Controller().SetCertificateTemplateForAllParishes(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCertificateTemplate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteCertificateTemplate(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal([nameof(ICertificateTemplateService.DeleteTemplateAsync)], _service.Calls);
        }

        [Fact]
        public async Task ClearCertificateTemplateForAllParishes_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ClearCertificateTemplateForAllParishes(8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal([nameof(ICertificateTemplateService.ClearForAllParishesAsync)], _service.Calls);
        }
    }
}
