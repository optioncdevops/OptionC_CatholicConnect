namespace CatholicConnect.Parish.Application.Tests.Services.ParishProfile
{
    /// <summary>
    /// Tests for the rich text of the parish History: the HTML of the shared editor is sanitised before the repository is called (a script tag, an event
    /// attribute and a javascript: link are removed, the allowed formatting and links stay), and an empty editor becomes null.
    /// </summary>
    public class ParishProfileServiceRichTextTests
    {
        private const string UnsafeHtml = "<p>Built <b onclick=\"steal()\">long</b> ago</p><script>alert(1)</script><a href=\"javascript:alert(2)\">bad</a> <a href=\"https://example.org/x\">good</a>";

        private readonly FakeParishProfileRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private ParishProfileService Service()
        {
            return new ParishProfileService(_repository, _files, TestUsers.SignedIn(), new FakeLegacySyncQueueService(), NullLogger<ParishProfileService>.Instance);
        }

        [Fact]
        public async Task UpdateParishAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", History = UnsafeHtml });

            string saved = Assert.IsType<string>(_repository.ReceivedInput?.History);
            Assert.DoesNotContain("<script", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("alert(1)", saved, StringComparison.Ordinal);
            Assert.DoesNotContain("onclick", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", saved, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<b>long</b>", saved, StringComparison.Ordinal);
            Assert.Contains("href=\"https://example.org/x\"", saved, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UpdateParishAsync_EmptyEditor_IsSavedAsNull()
        {
            await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", History = "<p><br></p>" });

            Assert.NotNull(_repository.ReceivedInput);
            Assert.Null(_repository.ReceivedInput.History);
        }
    }
}
