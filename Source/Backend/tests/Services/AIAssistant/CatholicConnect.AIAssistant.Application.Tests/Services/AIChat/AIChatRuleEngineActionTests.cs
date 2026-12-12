namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIChatRuleEngine.ScreenActionValues"/>: the values of a proposed change are screened only by the rules that protect data (secrets, identification numbers, other organizations), while the wording rules
    /// of an answer (links, routes, "I have created") do not apply to text the user reads on the card and approves; the ordinary reply screen is unchanged.
    /// </summary>
    public class AIChatRuleEngineActionTests
    {
        private static AIChatRuleContext Context(params string[] foreignNames)
        {
            return new AIChatRuleContext { OwnDioceseId = 11, OwnParishId = 22, PublishedRoutes = ["/families"], ForeignTenantNames = [.. foreignNames] };
        }

        /// <summary>A question that is itself a question ("should I add?") and options that read as commands pass; a statement in the question that claims a change was made is refused like any answer; a secret or another organization's name in an option is refused.</summary>
        [Fact]
        public void ScreenChoice_QuestionsAndCommandOptionsPass_ClaimsAndDataDoNot()
        {
            var context = Context("Other Diocese");

            Assert.True(AIChatRuleEngine.ScreenChoice("Which members should I add?", "Add Mary Jones and Peter Brown\nThe first two people in the portal's list", context).IsAllowed);
            Assert.False(AIChatRuleEngine.ScreenChoice("I have created the commission. Which members next?", "Add Mary Jones", context).IsAllowed);
            Assert.False(AIChatRuleEngine.ScreenChoice("Which members should I add?", "Add Mary Jones of Other Diocese", context).IsAllowed);
            Assert.False(AIChatRuleEngine.ScreenChoice("Which key?", "sk-abcdefghijklmnopqrstuvwxyz0123456789ABCD", context).IsAllowed);
            Assert.True(AIChatRuleEngine.ScreenChoice(null, null, context).IsAllowed);
        }

        /// <summary>An ordinary announcement text passes, including a web address, a path, a phone number and first-person wording that the answer screen would refuse.</summary>
        [Theory]
        [InlineData("Mass is at 5 pm on Sunday in the parish hall.")]
        [InlineData("More details at https://example.org/mass and www.example.org")]
        [InlineData("See /families for the form. I have created the schedule and I will add the rest.")]
        [InlineData("Call the office at (555) 123-4567 or write to office@example.org")]
        [InlineData("")]
        [InlineData(null)]
        public void ScreenActionValues_OrdinaryText_Passes(string? text)
        {
            var verdict = AIChatRuleEngine.ScreenActionValues(text, Context());

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Violations);
        }

        /// <summary>The same wording is refused by the answer screen, so the difference is deliberate: the proposal screen keeps only the data rules.</summary>
        [Fact]
        public void ScreenReply_TheSameWording_IsStillRefused()
        {
            Assert.False(AIChatRuleEngine.ScreenReply("I have created the schedule and see /unknown-page", Context()).IsAllowed);
        }

        /// <summary>A secret (a password, an API key, a bearer token, a private key) is refused with the sensitive-data refusal.</summary>
        [Theory]
        [InlineData("the wifi password: Tr0ub4dor&3 for guests")]
        [InlineData("use api_key=sk-ant-abcdefghijklmnop for the app")]
        [InlineData("Authorization: Bearer abcdefghijklmnopqrstuvwxyz0123")]
        [InlineData("-----BEGIN PRIVATE KEY----- abc")]
        public void ScreenActionValues_Secret_IsRefused(string text)
        {
            var verdict = AIChatRuleEngine.ScreenActionValues(text, Context());

            Assert.False(verdict.IsAllowed);
            Assert.Equal(AIChatText.RefusedSensitiveReply, verdict.Refusal);
            Assert.Contains(AIChatRuleCode.NoSecrets, verdict.Violations);
        }

        /// <summary>An identification number or a long card-like number is refused as restricted data.</summary>
        [Theory]
        [InlineData("my number is 123-45-6789")]
        [InlineData("card 4111 1111 1111 1111 expires soon")]
        public void ScreenActionValues_RestrictedNumber_IsRefused(string text)
        {
            var verdict = AIChatRuleEngine.ScreenActionValues(text, Context());

            Assert.False(verdict.IsAllowed);
            Assert.Equal(AIChatText.RefusedSensitiveReply, verdict.Refusal);
            Assert.Contains(AIChatRuleCode.RestrictedNeverLeaves, verdict.Violations);
        }

        /// <summary>The name of another organization, or an identifier of another organization, is refused with the tenant refusal.</summary>
        [Fact]
        public void ScreenActionValues_OtherOrganization_IsRefused()
        {
            var byName = AIChatRuleEngine.ScreenActionValues("Joint Mass with St Other Parish", Context("St Other Parish"));
            var byId = AIChatRuleEngine.ScreenActionValues("see parish id 999 for details", Context());

            Assert.False(byName.IsAllowed);
            Assert.Equal(AIChatText.RefusedTenant, byName.Refusal);
            Assert.False(byId.IsAllowed);
            Assert.Equal(AIChatText.RefusedTenant, byId.Refusal);
            Assert.True(AIChatRuleEngine.ScreenActionValues("Joint Mass with St Other Parish", Context()).IsAllowed);
        }

        /// <summary>Only the three data rules are reported, never a wording rule that the same text also breaks.</summary>
        [Fact]
        public void ScreenActionValues_ReportsOnlyTheDataRules()
        {
            var verdict = AIChatRuleEngine.ScreenActionValues("I have deleted it permanently, see /nowhere, password: Tr0ub4dor&3", Context());

            Assert.False(verdict.IsAllowed);
            Assert.All(verdict.Violations, code => Assert.Contains(code, new[] { AIChatRuleCode.NoSecrets, AIChatRuleCode.RestrictedNeverLeaves, AIChatRuleCode.TenantIsolation }));
            Assert.DoesNotContain(AIChatRuleCode.NoPermanentDelete, verdict.Violations);
            Assert.DoesNotContain(AIChatRuleCode.CatalogOnly, verdict.Violations);
        }

        /// <summary>The characters that hide a secret from a simple match (zero-width, fullwidth letters) do not hide it from the proposal screen either.</summary>
        [Fact]
        public void ScreenActionValues_HiddenSecret_IsStillRefused()
        {
            Assert.False(AIChatRuleEngine.ScreenActionValues("pass​word: Tr0ub4dor&3", Context()).IsAllowed);
        }
    }
}
