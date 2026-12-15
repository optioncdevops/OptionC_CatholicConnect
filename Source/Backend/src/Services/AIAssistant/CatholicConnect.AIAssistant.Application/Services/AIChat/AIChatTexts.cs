namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Picks the English or the Spanish wording of a portal chat text and the language a user is answered in. Pure functions, no state.
    /// </summary>
    public static class AIChatTexts
    {
        private static readonly HashSet<string> _refusalTexts = new(new[]
        {
            AIChatText.RefusedGeneral, AIChatText.RefusedRules, AIChatText.RefusedSensitiveInput, AIChatText.RefusedSensitiveReply, AIChatText.RefusedDelete,
            AIChatText.RefusedTenant, AIChatText.RefusedNoChange, AIChatText.RefusedRight, AIChatText.RefusedCatalog, AIChatText.DataLookupFailed, AIChatText.RefusedRestricted,
            AIChatText.SafetySupport, AIChatText.RefusedHarmful, AIChatText.RefusedPeopleData, AIChatText.RefusedIllegal
        }.SelectMany(text => new[] { Get(text, AIChatMessages.English), Get(text, AIChatMessages.Spanish) }), StringComparer.Ordinal);
        /// <summary>
        /// Resolves the language of the fixed texts: the user's language, else the account default, and English when it is automatic, empty or unknown.
        /// </summary>
        /// <param name="userLanguage">The language of the user on the account (en, es, auto), or null.</param>
        /// <param name="defaultLanguage">The default language of the account (en, es, auto), or null.</param>
        /// <returns>en or es.</returns>
        public static string ResolveLanguage(string? userLanguage, string? defaultLanguage)
        {
            string language = string.IsNullOrWhiteSpace(userLanguage) || userLanguage.Equals(AIChatMessages.Auto, StringComparison.OrdinalIgnoreCase) ? defaultLanguage ?? string.Empty : userLanguage;
            return language.Trim().Equals(AIChatMessages.Spanish, StringComparison.OrdinalIgnoreCase) ? AIChatMessages.Spanish : AIChatMessages.English;
        }

        /// <summary>
        /// Resolves the language of a text that is written before the user is known (a rate limit refusal): the first language of the Accept-Language header of the request.
        /// </summary>
        /// <param name="acceptLanguage">The Accept-Language header value, or null.</param>
        /// <returns>es when the first language is Spanish (es or es-XX), otherwise en.</returns>
        public static string ResolveRequestLanguage(string? acceptLanguage)
        {
            string first = (acceptLanguage ?? string.Empty).Split(',')[0].Split(';')[0].Trim();
            return first.Equals(AIChatMessages.Spanish, StringComparison.OrdinalIgnoreCase) || first.StartsWith(AIChatMessages.Spanish + "-", StringComparison.OrdinalIgnoreCase) ? AIChatMessages.Spanish : AIChatMessages.English;
        }

        /// <summary>
        /// Returns the wording of a text in a language.
        /// </summary>
        /// <param name="text">The meaning of the text.</param>
        /// <param name="language">en or es; anything else is English.</param>
        /// <returns>The sentence.</returns>
        public static string Get(AIChatText text, string language)
        {
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            return text switch
            {
                AIChatText.LimitReached => spanish ? AIChatMessages.LimitReachedEs : AIChatMessages.LimitReachedEn,
                AIChatText.LimitWarning => spanish ? AIChatMessages.LimitWarningEs : AIChatMessages.LimitWarningEn,
                AIChatText.NotAvailable => spanish ? AIChatMessages.NotAvailableEs : AIChatMessages.NotAvailableEn,
                AIChatText.NotEnabled => spanish ? AIChatMessages.NotEnabledEs : AIChatMessages.NotEnabledEn,
                AIChatText.UserNotAllowed => spanish ? AIChatMessages.UserNotAllowedEs : AIChatMessages.UserNotAllowedEn,
                AIChatText.KeyUnavailable => spanish ? AIChatMessages.KeyUnavailableEs : AIChatMessages.KeyUnavailableEn,
                AIChatText.ProviderError => spanish ? AIChatMessages.ProviderErrorEs : AIChatMessages.ProviderErrorEn,
                AIChatText.RefusedRules => spanish ? AIChatMessages.RefusedRulesEs : AIChatMessages.RefusedRulesEn,
                AIChatText.RefusedSensitiveInput => spanish ? AIChatMessages.RefusedSensitiveInputEs : AIChatMessages.RefusedSensitiveInputEn,
                AIChatText.RefusedSensitiveReply => spanish ? AIChatMessages.RefusedSensitiveReplyEs : AIChatMessages.RefusedSensitiveReplyEn,
                AIChatText.RefusedDelete => spanish ? AIChatMessages.RefusedDeleteEs : AIChatMessages.RefusedDeleteEn,
                AIChatText.RefusedTenant => spanish ? AIChatMessages.RefusedTenantEs : AIChatMessages.RefusedTenantEn,
                AIChatText.RefusedNoChange => spanish ? AIChatMessages.RefusedNoChangeEs : AIChatMessages.RefusedNoChangeEn,
                AIChatText.RefusedRight => spanish ? AIChatMessages.RefusedRightEs : AIChatMessages.RefusedRightEn,
                AIChatText.RefusedCatalog => spanish ? AIChatMessages.RefusedCatalogEs : AIChatMessages.RefusedCatalogEn,
                AIChatText.RefusedRestricted => spanish ? AIChatMessages.RefusedRestrictedEs : AIChatMessages.RefusedRestrictedEn,
                AIChatText.SafetySupport => spanish ? AIChatMessages.SafetySupportEs : AIChatMessages.SafetySupportEn,
                AIChatText.RefusedHarmful => spanish ? AIChatMessages.RefusedHarmfulEs : AIChatMessages.RefusedHarmfulEn,
                AIChatText.RefusedPeopleData => spanish ? AIChatMessages.RefusedPeopleDataEs : AIChatMessages.RefusedPeopleDataEn,
                AIChatText.RefusedIllegal => spanish ? AIChatMessages.RefusedIllegalEs : AIChatMessages.RefusedIllegalEn,
                AIChatText.PrefillReady => spanish ? AIChatMessages.PrefillReadyEs : AIChatMessages.PrefillReadyEn,
                AIChatText.PageFound => spanish ? AIChatMessages.PageFoundEs : AIChatMessages.PageFoundEn,
                AIChatText.PagesFound => spanish ? AIChatMessages.PagesFoundEs : AIChatMessages.PagesFoundEn,
                AIChatText.RefusedGeneral => spanish ? AIChatMessages.RefusedGeneralEs : AIChatMessages.RefusedGeneralEn,
                AIChatText.TooManyRequests => spanish ? AIChatMessages.TooManyRequestsEs : AIChatMessages.TooManyRequestsEn,
                AIChatText.DailyLimitUser => spanish ? AIChatMessages.DailyLimitUserEs : AIChatMessages.DailyLimitUserEn,
                AIChatText.DailyLimitAccount => spanish ? AIChatMessages.DailyLimitAccountEs : AIChatMessages.DailyLimitAccountEn,
                AIChatText.DataLookupFailed => spanish ? AIChatMessages.DataLookupFailedEs : AIChatMessages.DataLookupFailedEn,
                _ => spanish ? AIChatMessages.RefusedGeneralEs : AIChatMessages.RefusedGeneralEn
            };
        }

        /// <summary>
        /// Returns the text to show for a refused access reason, in the user's language.
        /// </summary>
        /// <param name="reasonCode">The ReasonCode of AIAssistant.usp_Access_Resolve.</param>
        /// <param name="language">en or es.</param>
        /// <returns>The sentence for the reason.</returns>
        public static string GetForReason(int reasonCode, string language)
        {
            var text = (AIAssistantReason)reasonCode switch
            {
                AIAssistantReason.NoAccount or AIAssistantReason.Disabled => AIChatText.NotEnabled,
                AIAssistantReason.UserNotAllowed => AIChatText.UserNotAllowed,
                AIAssistantReason.NoKey or AIAssistantReason.KeyInvalid => AIChatText.KeyUnavailable,
                AIAssistantReason.LimitReached => AIChatText.LimitReached,
                AIAssistantReason.Ok or AIAssistantReason.NoModel => AIChatText.NotAvailable,
                _ => AIChatText.NotAvailable
            };
            return Get(text, language);
        }

        /// <summary>
        /// Tells whether a stored message is one of the standard texts that replace a refused answer (a safety rule of the engine). Such a text adds nothing for the model, so the history sent to the
        /// model leaves it out. The comparison is exact (ordinal, after trimming), in English and in Spanish, and covers only the refusal texts: not the limit, availability or error texts, which
        /// are never stored as a message.
        /// </summary>
        /// <param name="text">The stored message text.</param>
        /// <returns>True when the text equals one of the standard refusal texts.</returns>
        public static bool IsRefusalText(string? text)
        {
            return !string.IsNullOrWhiteSpace(text) && _refusalTexts.Contains(text.Trim());
        }
    }
}
