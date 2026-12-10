namespace CatholicConnect.AIAssistant.Application.Contracts.AIAssistant
{
    /// <summary>
    /// Service contract of the portal side of the assistant (the Diocese and Parish users): whether the assistant is available to the signed-in user.
    /// Acts as the business-logic layer between AIAssistantController and IAIAssistantRepository.
    /// </summary>
    public interface IAIAssistantService
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the assistant is available to the signed-in portal user, with its name, greeting and language.
        /// </summary>
        /// <returns>ResultArgs containing an AIAssistantStatusResult.</returns>
        Task<ResultArgs> GetAIAssistantStatusAsync();

        #endregion GET Methods
    }
}
