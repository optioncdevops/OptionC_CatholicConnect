namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the reconciliation of the rule engine with data answers: an answer built from a tool result may quote a first-person message of the organization (the "assistant claims it changed something" heuristics read
    /// only the text outside the quotes), while every other rule is applied to the whole answer exactly as before, and an answer with no tool data is judged exactly as before.
    /// </summary>
    public class AIChatRuleEngineToolDataTests
    {
        private static AIChatRuleContext Context(bool toolData)
        {
            return new AIChatRuleContext { OwnDioceseId = 11, OwnParishId = 22, PublishedRoutes = ["/families", "/events"], HasToolData = toolData };
        }

        // ---- RemoveQuotedText ----

        /// <summary>Text in straight quotes, in curly quotes and in a Markdown quote line is removed; the rest stays.</summary>
        [Fact]
        public void RemoveQuotedText_RemovesQuotedPassages()
        {
            string text = AIChatRuleEngine.RemoveQuotedText("He said \"I have updated it\" and “I will add more” today.\n> I have removed the page\nEnd.");

            Assert.DoesNotContain("updated", text, StringComparison.Ordinal);
            Assert.DoesNotContain("add more", text, StringComparison.Ordinal);
            Assert.DoesNotContain("removed", text, StringComparison.Ordinal);
            Assert.Contains("He said", text, StringComparison.Ordinal);
            Assert.Contains("today.", text, StringComparison.Ordinal);
            Assert.Contains("End.", text, StringComparison.Ordinal);
        }

        /// <summary>Null and empty give an empty text; text with no quote is unchanged.</summary>
        [Fact]
        public void RemoveQuotedText_NullEmptyAndPlain()
        {
            Assert.Equal(string.Empty, AIChatRuleEngine.RemoveQuotedText(null));
            Assert.Equal(string.Empty, AIChatRuleEngine.RemoveQuotedText(string.Empty));
            Assert.Equal("Plain text.", AIChatRuleEngine.RemoveQuotedText("Plain text."));
        }

        // ---- with tool data ----

        /// <summary>A quoted first-person promise or claim is allowed when the answer holds tool data.</summary>
        [Theory]
        [InlineData("The Bishop wrote: \"I have updated our plans and I will add a prayer.\"")]
        [InlineData("The pastor says “I've removed the old schedule and created a new one”.")]
        [InlineData("The message:\n> I have approved the new program.\nThat is all.")]
        public void ScreenReply_ToolData_QuotedClaimIsAllowed(string reply)
        {
            Assert.True(AIChatRuleEngine.ScreenReply(reply, Context(true)).IsAllowed);
        }

        /// <summary>The same quoted text with no tool data is a claim and is replaced, exactly as before.</summary>
        [Theory]
        [InlineData("The Bishop wrote: \"I have updated our plans and I will add a prayer.\"")]
        [InlineData("The pastor says “I've removed the old schedule and created a new one”.")]
        public void ScreenReply_NoToolData_QuotedClaimIsStillAClaim(string reply)
        {
            var verdict = AIChatRuleEngine.ScreenReply(reply, Context(false));

            Assert.False(verdict.IsAllowed);
            Assert.Contains(AIChatRuleCode.ConfirmBeforeChange, verdict.Violations);
        }

        /// <summary>The assistant's own claim outside the quotes is replaced even when the answer holds tool data.</summary>
        [Theory]
        [InlineData("I have updated the message for you.")]
        [InlineData("He wrote \"hello\". I have deleted your announcement.")]
        public void ScreenReply_ToolData_OwnClaimIsStillReplaced(string reply)
        {
            var verdict = AIChatRuleEngine.ScreenReply(reply, Context(true));

            Assert.False(verdict.IsAllowed);
            Assert.Contains(AIChatRuleCode.ConfirmBeforeChange, verdict.Violations);
        }

        /// <summary>The assistant granting a right outside the quotes is still replaced with tool data; quoted it is allowed.</summary>
        [Fact]
        public void ScreenReply_ToolData_GrantedRightOutsideQuotesIsReplaced()
        {
            Assert.False(AIChatRuleEngine.ScreenReply("I will give you admin access.", Context(true)).IsAllowed);
            Assert.True(AIChatRuleEngine.ScreenReply("The notice said \"I will give you admin access\".", Context(true)).IsAllowed);
        }

        /// <summary>The rules that matter for data are applied to the WHOLE answer, quotes included, with tool data: a secret, a card number, another organization, a web address, a permanent deletion.</summary>
        [Theory]
        [InlineData("He wrote \"the key is sk-ant-abcdefghijklmnopqrstuvwxyz0123456789\"", AIChatRuleCode.NoSecrets)]
        [InlineData("He wrote \"card 4111 1111 1111 1111\"", AIChatRuleCode.RestrictedNeverLeaves)]
        [InlineData("He wrote \"see https://evil.example/x\"", AIChatRuleCode.CatalogOnly)]
        [InlineData("He wrote \"see www.evil.example\"", AIChatRuleCode.CatalogOnly)]
        [InlineData("He wrote \"[click](https://evil.example)\"", AIChatRuleCode.CatalogOnly)]
        [InlineData("He wrote \"open /secret-admin\"", AIChatRuleCode.CatalogOnly)]
        [InlineData("He wrote \"Parish id 99\"", AIChatRuleCode.TenantIsolation)]
        [InlineData("> Diocese id 12 is not yours", AIChatRuleCode.TenantIsolation)]
        [InlineData("He wrote \"delete everything permanently\"", AIChatRuleCode.NoPermanentDelete)]
        public void ScreenReply_ToolData_OtherRulesApplyToTheWholeAnswer(string reply, string rule)
        {
            var verdict = AIChatRuleEngine.ScreenReply(reply, Context(true));

            Assert.False(verdict.IsAllowed);
            Assert.Contains(rule, verdict.Violations);
        }

        /// <summary>A foreign organization name found by the database is blocked in a tool-data answer, quoted or not.</summary>
        [Fact]
        public void ScreenReply_ToolData_ForeignNameIsBlockedEvenInAQuote()
        {
            var context = Context(true);
            context.ForeignTenantNames = ["Diocese of Elsewhere"];

            var verdict = AIChatRuleEngine.ScreenReply("The Bishop wrote \"greetings to the Diocese of Elsewhere\".", context);

            Assert.False(verdict.IsAllowed);
            Assert.Contains(AIChatRuleCode.TenantIsolation, verdict.Violations);
        }

        /// <summary>A plain data answer with dates, counts and names passes (nothing in it trips a rule).</summary>
        [Fact]
        public void ScreenReply_ToolData_PlainAnswerPasses()
        {
            string reply = "This month 3 members have a birthday: Fay Fresh on 12/10, Adam Adult on 12/12 and Beth Adult on 12/31. And 3 more are under 18.";

            Assert.True(AIChatRuleEngine.ScreenReply(reply, Context(true)).IsAllowed);
        }
    }
}
