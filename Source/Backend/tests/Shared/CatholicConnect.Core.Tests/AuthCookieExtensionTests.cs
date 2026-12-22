namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="AuthCookieExtension"/>: the bearer handler takes the token from the Diocese sign-in cookie, keeps a token it already has, ignores the cookie
    /// on a POST without the CSRF header (refusal case), and the cookie is Strict outside Development.
    /// </summary>
    public class AuthCookieExtensionTests
    {
        /// <summary>
        /// A host environment with only its name set.
        /// </summary>
        /// <param name="name">The environment name.</param>
        private sealed class TestHostEnvironment(string name): IHostEnvironment
        {
            /// <summary>Gets or sets the environment name.</summary>
            public string EnvironmentName { get; set; } = name;

            /// <summary>Gets or sets the application name.</summary>
            public string ApplicationName { get; set; } = string.Empty;

            /// <summary>Gets or sets the content root path.</summary>
            public string ContentRootPath { get; set; } = string.Empty;

            /// <summary>Gets or sets the content root file provider.</summary>
            public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
        }

        /// <summary>
        /// Builds the message context of a request with the two sign-in cookies.
        /// </summary>
        /// <param name="method">The HTTP method.</param>
        /// <returns>The context.</returns>
        private static MessageReceivedContext Context(string method)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            http.Request.Headers.Cookie = AuthCookie.TokenCookieName + "=jwt-value; " + AuthCookie.CsrfCookieName + "=csrf-value";
            return new MessageReceivedContext(http, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), new JwtBearerOptions());
        }

        [Fact]
        public async Task OnMessageReceived_Get_TakesTheCookie()
        {
            var context = Context("GET");
            await AuthCookieExtension.OnMessageReceivedAsync(context);
            Assert.Equal("jwt-value", context.Token);
        }

        [Fact]
        public async Task OnMessageReceived_PostWithoutCsrf_LeavesTheRequestAnonymous()
        {
            var context = Context("POST");
            await AuthCookieExtension.OnMessageReceivedAsync(context);
            Assert.Null(context.Token);
        }

        [Fact]
        public async Task OnMessageReceived_KeepsATokenAlreadyFound()
        {
            var context = Context("GET");
            context.Token = "earlier";
            await AuthCookieExtension.OnMessageReceivedAsync(context);
            Assert.Equal("earlier", context.Token);
        }

        [Fact]
        public void AddAuthCookieReading_HooksTheBearerEvents()
        {
            var services = new ServiceCollection();
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddAuthCookieReading();

            var options = services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

            Assert.NotNull(options.Events.OnMessageReceived);
        }

        [Theory]
        [InlineData("Development", SameSiteMode.None)]
        [InlineData("Pilot", SameSiteMode.Strict)]
        [InlineData("Live", SameSiteMode.Strict)]
        public void CookieSameSite_IsStrictOutsideDevelopment(string environment, SameSiteMode expected)
        {
            var host = new TestHostEnvironment(environment);
            Assert.Equal(expected, AuthCookieExtension.CookieSameSite(host));
        }
    }
}
