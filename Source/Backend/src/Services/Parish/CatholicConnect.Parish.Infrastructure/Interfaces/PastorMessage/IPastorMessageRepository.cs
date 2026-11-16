namespace CatholicConnect.Parish.Infrastructure.Interfaces.PastorMessage
{
    /// <summary>
    /// Data access of the pastor message (Parish.usp_PastorMessage_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IPastorMessageRepository
    {
        /// <summary>Reads the pastor message of the parish with its last change.</summary>
        /// <returns>The message, or null when the parish has saved none.</returns>
        Task<PastorMessageResult?> GetAsync();

        /// <summary>Inserts or updates the pastor message of the parish.</summary>
        /// <param name="input">The message.</param>
        /// <returns>The outcome.</returns>
        Task<PastorMessageSaveResult> SaveAsync(PastorMessageDTO input);
    }
}
