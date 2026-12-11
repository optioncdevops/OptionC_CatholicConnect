namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="RequestOrigin"/>: the Origin header of the current request, trimmed, and an empty text when there is no request or no header.
    /// </summary>
    public class RequestOriginTests
    {
        /// <summary>
        /// The Origin header is returned trimmed.
        /// </summary>
        [Fact]
        public void Origin_HeaderPresent_ReturnsItTrimmed()
        {
            var http = new DefaultHttpContext();
            http.Request.Headers.Origin = " https://event.newoptionc.com ";

            Assert.Equal("https://event.newoptionc.com", new RequestOrigin(new HttpContextAccessor { HttpContext = http }).Origin);
        }

        /// <summary>
        /// No Origin header gives an empty text.
        /// </summary>
        [Fact]
        public void Origin_NoHeader_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, new RequestOrigin(new HttpContextAccessor { HttpContext = new DefaultHttpContext() }).Origin);
        }

        /// <summary>
        /// No current request gives an empty text.
        /// </summary>
        [Fact]
        public void Origin_NoHttpContext_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, new RequestOrigin(new HttpContextAccessor()).Origin);
        }
    }
}
