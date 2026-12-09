namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="MailContents.InstitutionComplianceReminder"/> (Institutions phase IN5): one table row per item with "Today" for an item due today, the Sign In link
    /// only when configured, and every value HTML-encoded.
    /// </summary>
    public class MailContentsComplianceReminderTests
    {
        private static List<ComplianceReminderMailLine> Lines()
        {
            return [new ComplianceReminderMailLine { PersonName = "Ada Lee", ItemName = "Safe Environment", DueOn = "30 Dec 2026", DaysLeft = 26 }, new ComplianceReminderMailLine { PersonName = "Bo Ray", ItemName = "CPR / First Aid", DueOn = "04 Dec 2026", DaysLeft = 0 }];
        }

        [Fact]
        public void Reminder_RowsLinkAndInstitution_AreInTheBody()
        {
            string html = MailContents.InstitutionComplianceReminder("Ada", "St Mary School", Lines(), "https://portal.example.org/sign-in");

            Assert.Contains("Hello Ada,", html, StringComparison.Ordinal);
            Assert.Contains("St Mary School", html, StringComparison.Ordinal);
            Assert.Contains("<td>Safe Environment</td>", html, StringComparison.Ordinal);
            Assert.Contains("<td>26</td>", html, StringComparison.Ordinal);
            Assert.Contains("<td>Today</td>", html, StringComparison.Ordinal);
            Assert.Contains("<a href=\"https://portal.example.org/sign-in\">", html, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(MailContents.InstitutionComplianceReminderSubject));
        }

        [Fact]
        public void Reminder_NoLink_LeavesTheLinkOut()
        {
            string html = MailContents.InstitutionComplianceReminder(null, "St Mary School", Lines(), null);

            Assert.DoesNotContain("<a href", html, StringComparison.Ordinal);
            Assert.Contains("Hello,", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Reminder_Markup_IsHtmlEncoded()
        {
            List<ComplianceReminderMailLine> lines = [new ComplianceReminderMailLine { PersonName = "<b>Ada</b>", ItemName = "<script>x</script>", DueOn = "today", DaysLeft = 1 }];

            string html = MailContents.InstitutionComplianceReminder("<i>Ada</i>", "<script>y</script>", lines, "https://example.org/\"><script>z</script>");

            Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<i>", html, StringComparison.Ordinal);
        }
    }
}
