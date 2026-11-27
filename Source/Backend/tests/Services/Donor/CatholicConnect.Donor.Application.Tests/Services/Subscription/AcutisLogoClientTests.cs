namespace CatholicConnect.Donor.Application.Tests.Services.Subscription
{
    /// <summary>
    /// Tests for <see cref="AcutisLogoClient"/>: no request without a usable base URL, the ParishAcutis path with the organisation id, a PNG or JPEG answer is the
    /// image, and anything else (404, another media type, an empty body) is null.
    /// </summary>
    public sealed class AcutisLogoClientTests: IDisposable
    {
        private readonly FakeAcutisLogoHandler _handler = new();

        private AcutisLogoClient Client(string baseUrl = "https://acutis.example.test/")
        {
            return new AcutisLogoClient(new FakeAcutisHttpClientFactory(_handler), Options.Create(new AcutisLogoSetting { BaseUrl = baseUrl }));
        }

        /// <summary>Disposes the handler.</summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        [Fact]
        public async Task GetLogoAsync_PngAnswer_ReturnsTheImageFromTheAcutisPath()
        {
            var logo = await Client().GetLogoAsync(1040);

            Assert.NotNull(logo);
            Assert.Equal("image/png", logo.ContentType);
            Assert.Equal([1, 2, 3], logo.Content);
            Assert.Equal("https://acutis.example.test/api/v1/OrganizationLogo/GetOrganizationLogoImage?organizationId=1040", Assert.Single(_handler.Requests).AbsoluteUri);
        }

        [Fact]
        public async Task GetLogoAsync_JpegAnswer_ReturnsTheJpegType()
        {
            _handler.MediaType = "image/jpeg";

            Assert.Equal("image/jpeg", (await Client().GetLogoAsync(1040))!.ContentType);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("<set-at-deployment>")]
        [InlineData("ftp://acutis.example.test")]
        public async Task GetLogoAsync_NoUsableBaseUrl_ReturnsNullWithoutARequest(string baseUrl)
        {
            Assert.Null(await Client(baseUrl).GetLogoAsync(1040));
            Assert.Empty(_handler.Requests);
        }

        [Fact]
        public async Task GetLogoAsync_NotFound_ReturnsNull()
        {
            _handler.Status = HttpStatusCode.NotFound;
            _handler.MediaType = "application/json";

            Assert.Null(await Client().GetLogoAsync(1040));
        }

        [Fact]
        public async Task GetLogoAsync_NotAnImage_ReturnsNull()
        {
            _handler.MediaType = "text/html";

            Assert.Null(await Client().GetLogoAsync(1040));
        }

        [Fact]
        public async Task GetLogoAsync_EmptyBody_ReturnsNull()
        {
            _handler.Body = [];

            Assert.Null(await Client().GetLogoAsync(1040));
        }
    }
}
