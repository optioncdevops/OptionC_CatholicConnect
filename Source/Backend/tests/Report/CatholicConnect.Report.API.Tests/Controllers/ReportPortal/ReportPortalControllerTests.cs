namespace CatholicConnect.Report.API.Tests.Controllers.ReportPortal
{
    /// <summary>
    /// Tests for <see cref="ReportPortalController"/>: every page answers 404 when the portal is off; a request without a signed-in user is sent
    /// to the sign-in page (the refusal case); a signed-in user sees the list and a known report's viewer page; a refused sign-in shows the API's
    /// message without the password; an accepted one goes to the list.
    /// </summary>
    public class ReportPortalControllerTests
    {
        private readonly PortalReportServiceFake _service = new();

        private ReportPortalController Controller(bool signedIn, bool enabled = true)
        {
            var user = signedIn ? new UserContextData { UserId = 7, RoleId = 2 } : new UserContextData();
            return new ReportPortalController(_service.Session(enabled), user) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public async Task EveryPage_PortalOff_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(Controller(signedIn: true, enabled: false).Index(null));
            Assert.IsType<NotFoundResult>(Controller(signedIn: true, enabled: false).Viewer(PrintCatalog.DioceseList));
            Assert.IsType<NotFoundResult>(Controller(signedIn: false, enabled: false).Login());
            Assert.IsType<NotFoundResult>(await Controller(signedIn: false, enabled: false).SignIn(new ReportPortalLoginForm()));
        }

        [Fact]
        public void Index_NotSignedIn_RedirectsToTheSignInPage()
        {
            var redirect = Assert.IsType<RedirectResult>(Controller(signedIn: false).Index(null));

            Assert.Equal(ReportPortalPaths.LoginFromList, redirect.Url);
        }

        [Theory]
        [InlineData(null, PrintModule.Diocese)]
        [InlineData("parish", PrintModule.Parish)]
        [InlineData("Donor", PrintModule.Donor)]
        [InlineData("Unknown", PrintModule.Diocese)]
        public void Index_SignedIn_ShowsTheReportsOfTheModule(string? module, PrintModule expected)
        {
            var view = Assert.IsType<ViewResult>(Controller(signedIn: true).Index(module));

            var section = Assert.IsType<PrintMenuSection>(view.Model);
            Assert.Equal(expected, section.Module);
            Assert.All(section.Items, item => Assert.Equal(expected, item.Module));
        }

        [Fact]
        public void Viewer_NotSignedIn_RedirectsToTheSignInPage()
        {
            var redirect = Assert.IsType<RedirectResult>(Controller(signedIn: false).Viewer(PrintCatalog.DioceseList));

            Assert.Equal(ReportPortalPaths.LoginFromPage, redirect.Url);
        }

        [Fact]
        public void Viewer_KnownReport_ShowsItsFilters()
        {
            var view = Assert.IsType<ViewResult>(Controller(signedIn: true).Viewer("dioceselist"));

            var item = Assert.IsType<PrintMenuItem>(view.Model);
            Assert.Equal(PrintCatalog.DioceseList, item.Name);
        }

        [Fact]
        public void Viewer_UnknownReport_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(Controller(signedIn: true).Viewer("Unknown"));
        }

        [Fact]
        public void Login_AlreadySignedIn_RedirectsToTheList()
        {
            var redirect = Assert.IsType<RedirectResult>(Controller(signedIn: true).Login());

            Assert.Equal(ReportPortalPaths.ListFromLogin, redirect.Url);
        }

        [Fact]
        public void Login_NotSignedIn_ShowsAnEmptyForm()
        {
            var view = Assert.IsType<ViewResult>(Controller(signedIn: false).Login());

            var form = Assert.IsType<ReportPortalLoginForm>(view.Model);
            Assert.Null(form.ErrorMessage);
        }

        [Fact]
        public async Task SignIn_Refused_ShowsTheApiMessageAndKeepsTheEmailOnly()
        {
            _service.SignInAnswer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ReportMessages.PortalInvalidCredentials };

            var view = Assert.IsType<ViewResult>(await Controller(signedIn: false).SignIn(new ReportPortalLoginForm { Email = "admin@example.org", Password = "wrong" }));

            Assert.Equal(nameof(ReportPortalController.Login), view.ViewName);
            var form = Assert.IsType<ReportPortalLoginForm>(view.Model);
            Assert.Equal(ReportMessages.PortalInvalidCredentials, form.ErrorMessage);
            Assert.Equal("admin@example.org", form.Email);
            Assert.Empty(form.Password);
        }

        [Fact]
        public async Task SignIn_Accepted_RedirectsToTheList()
        {
            var redirect = Assert.IsType<RedirectResult>(await Controller(signedIn: false).SignIn(new ReportPortalLoginForm { Email = "admin@example.org", Password = "Secret#123" }));

            Assert.Equal(ReportPortalPaths.ListFromLogin, redirect.Url);
        }

        [Fact]
        public void LogOut_Always_RedirectsToTheSignInPage()
        {
            var redirect = Assert.IsType<RedirectResult>(Controller(signedIn: true).LogOut());

            Assert.Equal(ReportPortalPaths.LoginFromPage, redirect.Url);
        }
    }
}
