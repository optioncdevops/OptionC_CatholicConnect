namespace CatholicConnect.AIAssistant.Application.Contracts.AIDataTool
{
    /// <summary>
    /// Service contract of the data answer loop of the portal chat: the router call, the tool run and the answer call. It uses the model call service for every call, so the keys, the adapters and the token counts are
    /// the ones of an ordinary chat message; it never talks to a provider itself.
    /// </summary>
    public interface IAIDataAnswerService
    {
        #region POST Methods

        /// <summary>
        /// Runs the data answer loop: calls the model with the tools block, and while the model replies with one valid tool request (at most DataToolMaxCallsPerMessage times) runs the tool and calls the model again
        /// with the result as UNTRUSTED DATA. A reply with no request is the answer. A request that cannot be read with certainty, or one beyond the calls left, runs nothing and is replaced by the standard "could not look
        /// it up" text.
        /// </summary>
        /// <param name="request">The model, the prompt blocks, the turns, the tools and the actions offered.</param>
        /// <returns>Every model call made, the final call, the tool runs, whether tools were used and the action request, if any.</returns>
        Task<AIDataAnswerResult> RunAsync(AIDataAnswerRequest request);

        #endregion POST Methods
    }
}
