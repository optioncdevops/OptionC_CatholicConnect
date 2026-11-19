namespace CatholicConnect.Diocese.Application.Tests.Services.BishopMessage
{
    /// <summary>
    /// Tests for the rich text of the Bishop's message: the HTML of the shared editor is sanitised before the repository is called (a script tag, an event
    /// attribute and a javascript: link are removed, the allowed formatting and links stay).
    /// </summary>
    public class BishopMessageRichTextTests
    {
        private const string UnsafeHtml = "<p>Peace <b onclick=\"steal()\">be</b> with you</p><script>alert(1)</script><a href=\"javascript:alert(2)\">bad</a> <a href=\"https://example.org/x\">good</a>";

        private readonly FakeBishopMessageRepository _repository = new();

        private BishopMessageService Service()
        {
            return new BishopMessageService(_repository, TestUsers.SignedIn(), NullLogger<BishopMessageService>.Instance);
        }

        [Fact]
        public async Task SaveMessageAsync_UnsafeHtml_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = UnsafeHtml });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            string saved = Assert.IsType<string>(_repository.ReceivedMessage);
            Assert.DoesNotContain("<script", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("alert(1)", saved, StringComparison.Ordinal);
            Assert.DoesNotContain("onclick", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", saved, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<b>be</b>", saved, StringComparison.Ordinal);
            Assert.Contains("href=\"https://example.org/x\"", saved, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveMessageAsync_PlainText_IsKeptAsText()
        {
            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "Peace be with you." });

            Assert.Equal("Peace be with you.", _repository.ReceivedMessage);
        }
    }
}
