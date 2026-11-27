namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationLogoController"/>: anonymous on purpose (Donor's server reads the logos), with exactly one read action and no write action, no
    /// feature right, its verb and catalog name, the image as a file, and the service's public read called once with the id.
    /// </summary>
    public class OrganizationLogoControllerTests
    {
        private readonly FakeOrganizationService _service = new();

        private OrganizationLogoController Controller()
        {
            return new OrganizationLogoController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Action_IsAnonymousWithoutAFeatureRight_AndIsTheOnlyAction()
        {
            var type = typeof(OrganizationLogoController);
            string[] actions = [.. type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Null(type.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(type, nameof(OrganizationLogoController.GetOrganizationLogoImage)));
            Assert.Null(type.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal([nameof(OrganizationLogoController.GetOrganizationLogoImage)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationLogoController.GetOrganizationLogoImage)));
            Assert.Equal(nameof(OrganizationLogoController.GetOrganizationLogoImage), Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, nameof(OrganizationLogoController.GetOrganizationLogoImage))).Name);
        }

        [Fact]
        public async Task GetOrganizationLogoImage_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [7, 8, 9];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetOrganizationLogoImage(1005);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IOrganizationService.GetPublicOrganizationLogoAsync)], _service.Calls);
            Assert.Equal(1005, _service.LastArgument);
        }

        [Fact]
        public async Task GetOrganizationLogoImage_NoLogo_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetOrganizationLogoImage(1005);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
