namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="ApiStartPage"/>: the start page shared by the gateway and every service.
    /// </summary>
    public class ApiStartPageTests
    {
        /// <summary>
        /// Builds a model with the two standard cards and no list.
        /// </summary>
        private static ApiStartPageModel BuildModel(IReadOnlyList<ApiStartPageItem>? items = null, string listHeading = "", string footer = "")
        {
            return new ApiStartPageModel(
                "Grant service",
                "Pick how you want to explore this service's API.",
                [
                    new ApiStartPageLink(ApiStartPage.SwaggerName, ApiStartPage.SwaggerDescription, "/swagger"),
                    new ApiStartPageLink(ApiStartPage.ScalarName, ApiStartPage.ScalarDescription, "/scalar")
                ],
                listHeading,
                "Every service has a prefix.",
                items ?? [],
                footer);
        }

        [Fact]
        public void Html_NullModel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ApiStartPage.Html(null!));
        }

        [Fact]
        public void Html_Model_HasTheTitleInTheHeadAndTheHeading()
        {
            string html = ApiStartPage.Html(BuildModel());

            Assert.Contains("<title>Grant service</title>", html, StringComparison.Ordinal);
            Assert.Contains("<h1>Grant service</h1>", html, StringComparison.Ordinal);
            Assert.Contains("Pick how you want to explore this service&#39;s API.", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_Links_AreRenderedAsCardsWithTheirNameDescriptionAndAddress()
        {
            string html = ApiStartPage.Html(BuildModel());

            Assert.Contains("<a class=\"card\" href=\"/swagger\"><h2>Swagger UI</h2><p>Try the endpoints in an interactive explorer.</p>", html, StringComparison.Ordinal);
            Assert.Contains("<a class=\"card\" href=\"/scalar\"><h2>Scalar</h2><p>Read the API reference in a modern, searchable layout.</p>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_NoListHeading_LeavesTheListOut()
        {
            string html = ApiStartPage.Html(BuildModel(items: [new ApiStartPageItem("Auth", "/auth/api/v1/{controller}/{action}")]));

            Assert.DoesNotContain("<ul", html, StringComparison.Ordinal);
            Assert.DoesNotContain("/auth/api/v1", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_ListHeading_RendersEachItemAsALabelWithCode()
        {
            ApiStartPageItem[] items = [new ApiStartPageItem("Auth", "/auth/api/v1/{controller}/{action}"), new ApiStartPageItem("User", "/user/api/v1/{controller}/{action}")];

            string html = ApiStartPage.Html(BuildModel(items, "Service paths"));

            Assert.Contains("<h3>Service paths</h3>", html, StringComparison.Ordinal);
            Assert.Contains("<li><strong>Auth</strong><code>/auth/api/v1/{controller}/{action}</code></li>", html, StringComparison.Ordinal);
            Assert.Contains("<li><strong>User</strong><code>/user/api/v1/{controller}/{action}</code></li>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_ListHeadingWithNoItems_RendersAnEmptyList()
        {
            string html = ApiStartPage.Html(BuildModel(listHeading: "Service paths"));

            Assert.Contains("<ul class=\"list\"></ul>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_Footer_IsRenderedInTheFooterElement()
        {
            string html = ApiStartPage.Html(BuildModel(footer: "Environment: Development"));

            Assert.Contains("<footer>Environment: Development</footer>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_MarkupInEveryText_IsHtmlEncoded()
        {
            const string Attack = "<script>alert(1)</script>";
            var model = new ApiStartPageModel(
                Attack,
                Attack,
                [new ApiStartPageLink(Attack, Attack, "/x\"><script>alert(2)</script>")],
                Attack,
                Attack,
                [new ApiStartPageItem(Attack, Attack)],
                Attack);

            string html = ApiStartPage.Html(model);

            Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_AnyModel_NeedsNoScriptAndLoadsNothingFromOutside()
        {
            string html = ApiStartPage.Html(BuildModel(items: [new ApiStartPageItem("Auth", "/auth")], listHeading: "Service paths", footer: "Environment: Development"));

            Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("src=", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("@import", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("http://", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", html, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Html_AnyModel_IsAFullDocumentThatSupportsDarkModeAndPhones()
        {
            string html = ApiStartPage.Html(BuildModel());

            Assert.StartsWith("<!DOCTYPE html>", html, StringComparison.Ordinal);
            Assert.Contains("name=\"viewport\"", html, StringComparison.Ordinal);
            Assert.Contains("prefers-color-scheme: dark", html, StringComparison.Ordinal);
        }
    }
}
