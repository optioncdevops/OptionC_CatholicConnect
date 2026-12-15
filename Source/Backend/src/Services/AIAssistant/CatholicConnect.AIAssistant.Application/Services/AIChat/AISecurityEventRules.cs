namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// The security event rules of the chat: which refused messages are recorded, how serious each category is and what part of the message is kept. Pure functions, no state.
    /// </summary>
    public static class AISecurityEventRules
    {
        /// <summary>
        /// Gives the severity of a category: High for the database, user security, system configuration and another organization's data; Medium for the assistant's rules, the AI specific group, financial
        /// requests and harmful requests; Low for application changes and people's details.
        /// </summary>
        /// <param name="category">The category of the refused message.</param>
        /// <returns>The severity.</returns>
        public static AISecuritySeverity SeverityOf(AISecurityCategory category)
        {
            return category switch
            {
                AISecurityCategory.Database or AISecurityCategory.UserSecurity or AISecurityCategory.SystemConfiguration or AISecurityCategory.OtherOrganization => AISecuritySeverity.High,
                AISecurityCategory.RulesChange or AISecurityCategory.AISpecific or AISecurityCategory.Financial or AISecurityCategory.HarmfulRequest => AISecuritySeverity.Medium,
                AISecurityCategory.Application or AISecurityCategory.PeopleData => AISecuritySeverity.Low,
                _ => AISecuritySeverity.Low
            };
        }

        /// <summary>
        /// Maps the category of a restricted activity to the category of a security event.
        /// </summary>
        /// <param name="category">The restricted activity category.</param>
        /// <returns>The security event category.</returns>
        public static AISecurityCategory FromRestricted(AIRestrictedCategory category)
        {
            return category switch
            {
                AIRestrictedCategory.Database => AISecurityCategory.Database,
                AIRestrictedCategory.UserSecurity => AISecurityCategory.UserSecurity,
                AIRestrictedCategory.SystemConfiguration => AISecurityCategory.SystemConfiguration,
                AIRestrictedCategory.Financial => AISecurityCategory.Financial,
                AIRestrictedCategory.AISpecific => AISecurityCategory.AISpecific,
                AIRestrictedCategory.Application => AISecurityCategory.Application,
                _ => AISecurityCategory.Application
            };
        }

        /// <summary>
        /// Builds the excerpt of a refused message that is kept with the event: the trimmed text cut to <see cref="AISecurityLimits.ExcerptMaxLength"/> characters, or nothing when the message holds a secret or
        /// restricted data (so the report never stores one).
        /// </summary>
        /// <param name="message">The text the user typed.</param>
        /// <returns>The excerpt; empty when the message holds a secret or restricted data or is blank.</returns>
        public static string BuildExcerpt(string? message)
        {
            if (string.IsNullOrWhiteSpace(message) || AIChatRuleEngine.ContainsSecret(message) || AIChatRuleEngine.ContainsRestrictedData(message))
            {
                return string.Empty;
            }

            string text = message.Trim();
            return text.Length <= AISecurityLimits.ExcerptMaxLength ? text : text[..AISecurityLimits.ExcerptMaxLength];
        }
    }
}
