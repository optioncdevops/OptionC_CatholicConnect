namespace CatholicConnect.Report.API.Controllers.ReportPortal
{
    /// <summary>
    /// The Report Portal pages (MVC views under /reports): the sign-in, the list of the reports (PrintMenu) and a report's viewer page with its
    /// parameter box, with Print and Back. The pages answer 404 unless ReportPortal:Enabled is true. The sign-in checks an Acutis account in SQL
    /// Server and keeps the token in an HttpOnly cookie; the report data is still refused by the report service when that account's role has no
    /// right. Hidden from Swagger: these are HTML pages, not API endpoints.
    /// </summary>
    /// <param name="session">The Report Portal sign-in session.</param>
    /// <param name="userContext">The signed-in user of the request, built from the validated token (the cookie or a bearer header).</param>
    [AllowAnonymous]
    [Route(ReportPortalPaths.Root)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Report, IgnoreApi = true)]
    [SwaggerTag(ReportSwaggerOperationDocs.ReportPortalControllerDescription)]
    public class ReportPortalController(ReportPortalSession session, UserContextData userContext): Controller
    {
        /// <summary>
        /// Shows the reports of the module chosen in the menu bar, or redirects to the sign-in page when not signed in.
        /// </summary>
        /// <param name="module">The module of the menu bar (Diocese, Parish, Event or Donor); absent or unknown shows Diocese.</param>
        /// <returns>The list view, a redirect, or 404 when the portal is off.</returns>
        [HttpGet]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.PortalIndexSummary, Description = ReportSwaggerOperationDocs.PortalIndexDescription)]
        public IActionResult Index([FromQuery(Name = ReportPortalPaths.ModuleQuery)] string? module)
        {
            return !session.IsEnabled ? NotFound() : userContext.UserId <= 0 ? Redirect(ReportPortalPaths.LoginFromList) : View(PrintMenu.Section(module));
        }

        /// <summary>
        /// Shows the viewer page of one report with its parameter box, or redirects to the sign-in page when not signed in.
        /// </summary>
        /// <param name="name">The report name (a PrintMenu item).</param>
        /// <returns>The viewer view, a redirect, or 404 when the portal is off or the report is not in the list.</returns>
        [HttpGet(ReportPortalPaths.Viewer)]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.PortalViewerSummary, Description = ReportSwaggerOperationDocs.PortalViewerDescription)]
        public IActionResult Viewer(string name)
        {
            return !session.IsEnabled ? NotFound() : userContext.UserId <= 0 ? Redirect(ReportPortalPaths.LoginFromPage) : PrintMenu.Find(name) is { } item ? View(item) : NotFound();
        }

        /// <summary>
        /// Shows the sign-in page, or the list when already signed in.
        /// </summary>
        /// <returns>The sign-in view, a redirect, or 404 when the portal is off.</returns>
        [HttpGet(ReportPortalPaths.Login)]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.PortalLoginSummary, Description = ReportSwaggerOperationDocs.PortalLoginDescription)]
        public IActionResult Login()
        {
            return !session.IsEnabled ? NotFound() : userContext.UserId > 0 ? Redirect(ReportPortalPaths.ListFromLogin) : View(new ReportPortalLoginForm());
        }

        /// <summary>
        /// Checks the posted credentials; on success sets the token cookie and goes to the list, otherwise shows the API's message on the sign-in page.
        /// </summary>
        /// <param name="form">The e-mail and password typed.</param>
        /// <returns>A redirect to the list, the sign-in view with the message, or 404 when the portal is off.</returns>
        [HttpPost(ReportPortalPaths.Login)]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(ReportPortalRateLimit.PolicyName)]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.PortalSignInSummary, Description = ReportSwaggerOperationDocs.PortalSignInDescription)]
        public async Task<IActionResult> SignIn([FromForm] ReportPortalLoginForm form)
        {
            return !session.IsEnabled ? NotFound() : await session.SignInAsync(form, Response) is { } message ? View(nameof(Login), new ReportPortalLoginForm { Email = form.Email, ErrorMessage = message }) : Redirect(ReportPortalPaths.ListFromLogin);
        }

        /// <summary>
        /// Removes the token cookie and goes to the sign-in page.
        /// </summary>
        /// <returns>A redirect to the sign-in page.</returns>
        [HttpPost(ReportPortalPaths.Logout)]
        [ValidateAntiForgeryToken]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.PortalSignOutSummary, Description = ReportSwaggerOperationDocs.PortalSignOutDescription)]
        public IActionResult LogOut()
        {
            return Redirect(ReportPortalSession.SignOut(Response));
        }
    }
}
