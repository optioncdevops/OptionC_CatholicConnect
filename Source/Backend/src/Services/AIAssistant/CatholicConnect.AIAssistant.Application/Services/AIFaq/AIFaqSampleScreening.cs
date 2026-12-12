namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// The screen of the chat-derived text of a question statistic (its sample question and sample answer), written once for the two callers that turn a statistic into a FAQ entry: the Make FAQ Entry
    /// button (AIQuestionService.PromoteAIQuestionAsync) and the automatic FAQ job (AIFaqAutoLearnService). Both screen with IAIFaqScreeningService, the same checks as a staff-written answer: personal data,
    /// the safety rules of the chat and the names of EVERY organization.
    /// </summary>
    public static class AIFaqSampleScreening
    {
        /// <summary>
        /// Screens one text.
        /// </summary>
        /// <remarks>
        /// Purpose: One screen call with the verdict reduced to the rule code, so a caller keeps one null check.
        /// Business Logic: The text is trimmed and screened for the portal. A refusal without a rule code gives an empty text, so a refusal is never mistaken for a pass.
        /// Response Details: Null when the text is allowed; otherwise the code of the first rule it broke (never null for a refusal).
        /// </remarks>
        /// <param name="screening">The screen of a FAQ answer.</param>
        /// <param name="text">The text to screen.</param>
        /// <param name="portalCode">The portal whose catalog the text may name pages of.</param>
        /// <returns>Null when allowed, otherwise the rule code (empty when the verdict names none).</returns>
        public static async Task<string?> ScreenTextAsync(IAIFaqScreeningService screening, string text, string portalCode)
        {
            ArgumentNullException.ThrowIfNull(screening);
            ArgumentNullException.ThrowIfNull(text);
            var verdict = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = text.Trim(), PortalCode = portalCode });
            return verdict.IsAllowed ? null : verdict.RuleCode ?? string.Empty;
        }

        /// <summary>
        /// Screens the sample question and then the sample answer of a question statistic.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a statistic whose chat-derived text could not be given as a FAQ answer, before a Draft entry is made from it.
        /// Business Logic: A blank sample question means nothing is screened (the procedure then answers that no sample is held). The sample question (which becomes the question and the phrase of the entry) is
        /// screened first; only when it passes and a sample answer is held is the sample answer screened. The first rule broken ends the screen.
        /// Response Details: Null when everything that is held is allowed; otherwise the code of the first rule broken (empty when the verdict names none).
        /// </remarks>
        /// <param name="screening">The screen of a FAQ answer.</param>
        /// <param name="sampleQuestion">The sample question, or null.</param>
        /// <param name="sampleAnswer">The sample answer, or null.</param>
        /// <param name="portalCode">The portal of the statistic.</param>
        /// <returns>Null when allowed, otherwise the rule code of the refusal.</returns>
        public static async Task<string?> ScreenSampleAsync(IAIFaqScreeningService screening, string? sampleQuestion, string? sampleAnswer, string portalCode)
        {
            ArgumentNullException.ThrowIfNull(screening);
            string? refusedBy = null;
            if (!string.IsNullOrWhiteSpace(sampleQuestion))
            {
                refusedBy = await ScreenTextAsync(screening, sampleQuestion, portalCode);
                if (refusedBy is null && !string.IsNullOrWhiteSpace(sampleAnswer))
                {
                    refusedBy = await ScreenTextAsync(screening, sampleAnswer, portalCode);
                }
            }

            return refusedBy;
        }
    }
}
