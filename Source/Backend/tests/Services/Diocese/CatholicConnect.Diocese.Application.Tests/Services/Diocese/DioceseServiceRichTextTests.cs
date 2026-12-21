namespace CatholicConnect.Diocese.Application.Tests.Services.Diocese
{
    /// <summary>
    /// Tests for the rich text of the diocese History: the HTML of the shared editor is sanitised before the repository is called (a script tag, an event
    /// attribute and a javascript: link are removed, the allowed formatting and links stay), and an empty editor becomes null.
    /// </summary>
    public class DioceseServiceRichTextTests
    {
        private const string UnsafeHtml = "<p>Founded <b onclick=\"steal()\">long</b> ago</p><script>alert(1)</script><a href=\"javascript:alert(2)\">bad</a> <a href=\"https://example.org/x\">good</a>";

        private readonly FakeDioceseRepository _repository = new();

        private DioceseService Service()
        {
            return new DioceseService(_repository, TestUsers.SignedIn(), new FakeLegacySyncQueueService(), NullLogger<DioceseService>.Instance);
        }

        [Fact]
        public async Task UpdateDioceseAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            var result = await Service().UpdateDioceseAsync(new DioceseDTO { History = UnsafeHtml });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            string saved = Assert.IsType<string>(_repository.ReceivedHistory);
            Assert.DoesNotContain("<script", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("alert(1)", saved, StringComparison.Ordinal);
            Assert.DoesNotContain("onclick", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", saved, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<b>long</b>", saved, StringComparison.Ordinal);
            Assert.Contains("href=\"https://example.org/x\"", saved, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("<p><br></p>")]
        public async Task UpdateDioceseAsync_EmptyHistory_IsSavedAsNull(string? history)
        {
            await Service().UpdateDioceseAsync(new DioceseDTO { History = history });

            Assert.Null(_repository.ReceivedHistory);
        }

        /// <summary>
        /// The landline is saved as national digits with its country code kept apart, whatever formatting or leading code was typed; with no number the code is cleared.
        /// </summary>
        /// <param name="code">The typed country code.</param>
        /// <param name="phone">The typed number.</param>
        /// <param name="expectedCode">The code that reaches the repository.</param>
        /// <param name="expectedPhone">The number that reaches the repository.</param>
        [Theory]
        [InlineData("+1", "(202) 555-0123", "+1", "2025550123")]
        [InlineData("+1", "202-555-0123", "+1", "2025550123")]
        [InlineData("+1", "+1 202.555.0123", "+1", "2025550123")]
        [InlineData("+1", "12025550123", "+1", "2025550123")]
        [InlineData("+91", "98765 43210", "+91", "9876543210")]
        [InlineData(null, "(202) 555-0123", null, "2025550123")]
        [InlineData("+1", "", null, null)]
        [InlineData("+1", null, null, null)]
        public async Task UpdateDioceseAsync_Landline_IsSavedAsNationalDigitsWithItsCode(string? code, string? phone, string? expectedCode, string? expectedPhone)
        {
            await Service().UpdateDioceseAsync(new DioceseDTO { LandlineCountryCode = code, Phone = phone });

            Assert.Equal(expectedCode, _repository.ReceivedLandlineCountryCode);
            Assert.Equal(expectedPhone, _repository.ReceivedPhone);
        }
    }
}
