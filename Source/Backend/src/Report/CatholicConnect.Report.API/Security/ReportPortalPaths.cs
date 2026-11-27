namespace CatholicConnect.Report.API.Security
{
    /// <summary>
    /// The routes of the Report Portal pages and the relative redirects between them. Every redirect and link is relative, so the pages work both
    /// directly (http://localhost:5088/reports) and behind the gateway, which removes its /report prefix (https://localhost:5080/report/reports).
    /// </summary>
    public static class ReportPortalPaths
    {
        /// <summary>The route of the report list; the other pages are below it.</summary>
        public const string Root = "reports";

        /// <summary>The route of the sign-in page and its form (below Root).</summary>
        public const string Login = "login";

        /// <summary>The route of the sign-out form (below Root).</summary>
        public const string Logout = "logout";

        /// <summary>The route of a report's viewer page (below Root).</summary>
        public const string Viewer = "{name}";

        /// <summary>From the report list (/reports) to the sign-in page.</summary>
        public const string LoginFromList = "reports/login";

        /// <summary>From a page below Root (/reports/{name}, /reports/logout) to the sign-in page.</summary>
        public const string LoginFromPage = "login";

        /// <summary>From the sign-in page (/reports/login) to the report list.</summary>
        public const string ListFromLogin = "../reports";

        /// <summary>From a report's viewer page (/reports/{name}) back to the report list (the Back button and the menu bar).</summary>
        public const string ListFromViewer = "../reports";

        /// <summary>The query value of the report list that names the module of the menu bar (/reports?module=Parish).</summary>
        public const string ModuleQuery = "module";

        /// <summary>
        /// The relative link to the report list of a module.
        /// </summary>
        /// <param name="listPath">The relative path of the list from the current page (Root on the list, ListFromViewer on a viewer page).</param>
        /// <param name="module">The module.</param>
        /// <returns>The link, for example "reports?module=Parish".</returns>
        public static string ModuleLink(string listPath, PrintModule module)
        {
            return listPath + "?" + ModuleQuery + "=" + module;
        }

        /// <summary>The cookie that carries the Report Portal token (HttpOnly, Secure, SameSite=Strict).</summary>
        public const string TokenCookie = "CatholicConnect.ReportPortal";
    }
}
