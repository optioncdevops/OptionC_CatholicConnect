namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomerKey
{
    /// <summary>
    /// Service contract of the two staff calls to the model provider: the connection test of one key and the test message of one AI customer. Both are for Acutis staff only (the
    /// controllers carry the staff right) and go through the same provider path as the portal chat.
    /// </summary>
    public interface IAIKeyTestService
    {
        #region POST Methods

        /// <summary>
        /// Tests one key with a minimal request and sets its status.
        /// </summary>
        /// <param name="input">The key.</param>
        /// <returns>ResultArgs with an AIKeyTestResult, or the refusal.</returns>
        Task<ResultArgs> TestAIKeyAsync(AIKeyTestDTO input);

        /// <summary>
        /// Sends one short message through the access chain, the key and the provider of one AI customer and records the usage against its account.
        /// </summary>
        /// <param name="input">The AI customer and the optional message.</param>
        /// <returns>ResultArgs with an AITestMessageResult, or the refusal.</returns>
        Task<ResultArgs> SendAICustomerTestMessageAsync(AICustomerTestMessageDTO input);

        #endregion POST Methods
    }
}
