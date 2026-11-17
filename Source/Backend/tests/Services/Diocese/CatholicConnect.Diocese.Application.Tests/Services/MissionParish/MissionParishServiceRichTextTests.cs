namespace CatholicConnect.Diocese.Application.Tests.Services.MissionParish
{
    /// <summary>
    /// Tests for the rich text of the mission parish History: the HTML of the shared editor is sanitised before the repository is called on an add and on an
    /// update (a script tag, an event attribute and a javascript: link are removed, the allowed formatting and links stay), and an empty editor becomes null.
    /// </summary>
    public class MissionParishServiceRichTextTests
    {
        private const string UnsafeHtml = "<p>Built <b onclick=\"steal()\">long</b> ago</p><script>alert(1)</script><a href=\"javascript:alert(2)\">bad</a> <a href=\"https://example.org/x\">good</a>";

        private readonly FakeMissionParishRepository _repository = new();

        private MissionParishService Service()
        {
            return new MissionParishService(_repository, TestUsers.SignedIn(), NullLogger<MissionParishService>.Instance);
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
        public async Task AddMissionParishAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().AddMissionParishAsync(new MissionParishDTO { History = UnsafeHtml });

            AssertSafe(_repository.ReceivedHistory);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_UnsafeHistory_IsSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { History = UnsafeHtml });

            AssertSafe(_repository.ReceivedHistory);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_EmptyEditor_IsSavedAsNull()
        {
            await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { History = "<p><br></p>" });

            Assert.Null(_repository.ReceivedHistory);
        }
    }
}
