namespace CatholicConnect.AIAssistant.Application.Contracts.AIFaq
{
    /// <summary>
    /// The chat's side of the FAQ: find an answer for a question before any model call, and record what was answered and asked. None of its methods throws: a FAQ error is logged as a warning and the chat
    /// goes on with the model, because the FAQ and the statistics are savings and a view of the traffic, never a reason for a chat to fail.
    /// </summary>
    public interface IAIFaqChatService
    {
        #region GET Methods

        /// <summary>
        /// Finds the FAQ answer for a question: the Active entry of the portal, page and language that has the same normalized question, else the entry whose phrase has a keyword overlap at or above
        /// the threshold. The answer is checked against the chat language and the safety rules of the chat, and a question that looks like it carries personal data is never answered from the FAQ.
        /// </summary>
        /// <param name="request">The portal, page, language and message.</param>
        /// <returns>The answer to give, or null when the FAQ is switched off, has no answer, the answer was refused, or anything failed.</returns>
        Task<AIFaqChatAnswer?> FindAnswerAsync(AIFaqChatRequest request);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an answer from the FAQ: the hit counters and the usage row (Source FAQ, no tokens), and the question statistic.
        /// </summary>
        /// <param name="request">What was answered.</param>
        /// <returns>A task that ends when the records are written or have failed (the failure is logged).</returns>
        Task RecordFaqAnswerAsync(AIFaqAnsweredRequest request);

        /// <summary>
        /// Records the question statistic of a question the model answered, with the samples when they may be kept.
        /// </summary>
        /// <param name="request">The question and the answer that was shown.</param>
        /// <returns>A task that ends when the statistic is written or has failed (the failure is logged).</returns>
        Task RecordModelAnswerAsync(AIModelAnsweredRequest request);

        /// <summary>
        /// Records the rating the user gave an answer in the question statistics: the thumbs counters of the question the answer belongs to and of the FAQ entry it came from; a thumbs down on a FAQ
        /// answer flags the entry for review. It never changes the rating itself, which the caller already saved.
        /// </summary>
        /// <param name="request">The rated answer, the account and the rating before and after.</param>
        /// <returns>A task that ends when the counters are written or have failed (the failure is logged).</returns>
        Task RecordFeedbackAsync(AIFaqFeedbackRequest request);

        #endregion POST Methods
    }
}
