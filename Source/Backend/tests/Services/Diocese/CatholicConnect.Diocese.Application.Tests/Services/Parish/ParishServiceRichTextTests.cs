namespace CatholicConnect.Diocese.Application.Tests.Services.Parish
{
    /// <summary>
    /// Tests for the rich text of the parish History: the HTML of the shared editor is sanitised before the repository is called on an add and on an update
    /// (a script tag, an event attribute and a javascript: link are removed, the allowed formatting and links stay), and an empty editor becomes null.
    /// </summary>
    public class ParishServiceRichTextTests
    {
        private const string UnsafeHtml = "<p>Built <b onclick=\"steal()\">long</b> ago</p><script>alert(1)</script><a href=\"javascript:alert(2)\">bad</a> <a href=\"https://example.org/x\">good</a>";

        private readonly FakeParishRepository _repository = new();
        private readonly FakeLegacySyncQueueService _sync = new();
        private readonly FakeFileHandlerService _files = new();

        private ParishService Service()
        {
            return new ParishService(_repository, _files, TestUsers.SignedIn(), _sync, NullLogger<ParishService>.Instance);
        }

        private static void AssertSafe(string? saved)
        {
            string text = Assert.IsType<string>(saved);
            Assert.DoesNotContain("<script", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("alert(1)", text, StringComparison.Ordinal);
            Assert.DoesNotContain("onclick", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<b>long</b>", text, StringComparison.Ordinal);
            Assert.Contains("href=\"https://example.org/x\"", text, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AddParishAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password", History = UnsafeHtml });

            AssertSafe(_repository.ReceivedHistory);
        }

        [Fact]
        public async Task UpdateParishAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().UpdateParishAsync(new ParishUpdateDTO { History = UnsafeHtml });

            AssertSafe(_repository.ReceivedHistory);
        }

        [Fact]
        public async Task UpdateParishAsync_EmptyEditor_IsSavedAsNull()
        {
            await Service().UpdateParishAsync(new ParishUpdateDTO { History = "<p><br></p>" });

            Assert.Null(_repository.ReceivedHistory);
        }
    }
}
