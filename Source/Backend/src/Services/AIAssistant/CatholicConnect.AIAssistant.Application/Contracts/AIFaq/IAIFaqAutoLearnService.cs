namespace CatholicConnect.AIAssistant.Application.Contracts.AIFaq
{
    /// <summary>
    /// Service contract of the automatic FAQ job: it makes FAQ entries from the questions people ask most and activates them, with no signed-in user and no human step. It is called by the hosted
    /// service of the API, not by an endpoint. It logs counts only and never throws.
    /// </summary>
    public interface IAIFaqAutoLearnService
    {
        #region POST Methods

        /// <summary>
        /// Runs one cycle of the job: reads the candidate questions, screens each, makes a Draft entry and activates it. A question that fails is logged and the batch goes on.
        /// </summary>
        /// <returns>ResultArgs containing the AIFaqAutoLearnRunResult, with Success (also when the job is switched off or a question failed) and InternalServerError when the candidates could not be read.</returns>
        Task<ResultArgs> RunAIFaqAutoLearnAsync();

        #endregion POST Methods
    }
}
