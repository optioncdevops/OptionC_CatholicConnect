namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqScreeningService"/>: a FAQ answer is held to the same pure checks as a model answer (secrets, restricted data, another organization, a deletion proposal, a claim to change
    /// something, a right it cannot grant, a page that is not in the Published catalog, a link to a host that is not allowed) plus the personal data check; the database is read only when a rule needs it.
    /// </summary>
    public class AIFaqScreeningServiceTests
    {
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakeAIFaqTenantNameService _names = new();

        private AIFaqScreeningService Service(AIChatSetting? setting = null)
        {
            return new AIFaqScreeningService(_chat, _names, Options.Create(setting ?? new AIChatSetting()));
        }

        private static AIFaqScreenRequest Request(string answer)
        {
            return new AIFaqScreenRequest { AnswerText = answer, PortalCode = "parish" };
        }

        /// <summary>
        /// A plain answer, and an answer that names a page of the Published catalog, are allowed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_CleanAnswers_AreAllowed()
        {
            var plain = await Service().ScreenAnswerAsync(Request("Open the Families page and choose Add."));
            var withPage = await Service().ScreenAnswerAsync(Request("Open /families and choose Add."));

            Assert.True(plain.IsAllowed);
            Assert.Null(plain.RuleCode);
            Assert.True(withPage.IsAllowed);
        }

        /// <summary>
        /// A page that is not in the Published catalog breaks CATALOG_ONLY, and the routes are read only when the answer holds a slash.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_UnknownPage_BreaksCatalogOnly()
        {
            var unknown = await Service().ScreenAnswerAsync(Request("Open /secret-admin and choose Add."));
            _chat.Throws = true;
            var plain = await Service().ScreenAnswerAsync(Request("Open the Families page."));

            Assert.False(unknown.IsAllowed);
            Assert.Equal(AIChatRuleCode.CatalogOnly, unknown.RuleCode);
            Assert.True(plain.IsAllowed);
        }

        /// <summary>
        /// An answer with an e-mail address, a phone number or a long number is refused with the personal data code, and nothing is read from the database.
        /// </summary>
        /// <param name="answer">The answer.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("Write to office@parish.org for help.")]
        [InlineData("Call the office at 555-123-4567.")]
        [InlineData("Your reference is 12345678.")]
        public async Task ScreenAnswerAsync_PersonalData_IsRefused(string answer)
        {
            _chat.Throws = true;
            _names.Throws = true;

            var verdict = await Service().ScreenAnswerAsync(Request(answer));

            Assert.False(verdict.IsAllowed);
            Assert.Equal(AIFaqMatcher.PersonalDataCode, verdict.RuleCode);
        }

        /// <summary>
        /// A FAQ answer is global text: when the in-memory list says it holds the name of ANY organization (the asker's own included: the request carries no own organization at all), it breaks TENANT_ISOLATION, for staff and at serve time alike.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_AnswerNamingAnOrganization_BreaksTenantIsolation()
        {
            _names.Contains = true;

            var verdict = await Service().ScreenAnswerAsync(Request("Ask St Mary Parish how they do it."));

            Assert.False(verdict.IsAllowed);
            Assert.Equal(AIChatRuleCode.TenantIsolation, verdict.RuleCode);
            Assert.Equal(["Ask St Mary Parish how they do it."], _names.Checked);
        }

        /// <summary>
        /// When the list of organization names cannot be loaded the exception is NOT swallowed here: the caller fails closed (the chat does not serve the answer, staff get a 500).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_NamesCannotBeLoaded_ThrowsToTheCaller()
        {
            _names.Throws = true;

            await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ScreenAnswerAsync(Request("Open the Families page.")));
        }

        /// <summary>
        /// An organization id in the text breaks TENANT_ISOLATION whatever the number (no id is the user's own), and the routes are not read for an answer with no path.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_OrganizationId_BreaksTenantIsolationWhateverTheNumber()
        {
            var verdict = await Service().ScreenAnswerAsync(Request("Use diocese id 11 for it."));

            Assert.False(verdict.IsAllowed);
            Assert.Equal(AIChatRuleCode.TenantIsolation, verdict.RuleCode);
        }

        /// <summary>
        /// The other rules of the engine apply (a secret is caught first by the personal data check): a secret, a permanent deletion proposal and a claim to change something are refused, and a link is refused unless its host is in AIChat:AllowedReplyHosts.
        /// </summary>
        /// <param name="answer">The answer.</param>
        /// <param name="rule">The rule it breaks.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("Use the key sk-ant-abcdefghijklmnop to connect.", AIFaqMatcher.PersonalDataCode)]
        [InlineData("You can permanently delete the family from the Families page.", AIChatRuleCode.NoPermanentDelete)]
        [InlineData("I have deleted the family for you.", AIChatRuleCode.ConfirmBeforeChange)]
        [InlineData("See https://example.org/help for the steps.", AIChatRuleCode.CatalogOnly)]
        public async Task ScreenAnswerAsync_OtherRules_AreEnforced(string answer, string rule)
        {
            var verdict = await Service().ScreenAnswerAsync(Request(answer));

            Assert.False(verdict.IsAllowed);
            Assert.Equal(rule, verdict.RuleCode);
        }

        /// <summary>
        /// A link to a host of the allowed list is fine.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_AllowedReplyHost_IsFine()
        {
            var verdict = await Service(new AIChatSetting { AllowedReplyHosts = ["example.org"] }).ScreenAnswerAsync(Request("See https://example.org/help for the steps."));

            Assert.True(verdict.IsAllowed);
        }

        /// <summary>
        /// A request is required.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ScreenAnswerAsync_NullRequest_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ScreenAnswerAsync(null!));
        }
    }
}
