namespace CatholicConnect.Parish.Application.Contracts.PastorMessage
{
    /// <summary>
    /// Business operations of the pastor message of the signed-in user's parish (menu "Pastor Message", P56).
    /// </summary>
    public interface IPastorMessageService
    {
        /// <summary>Returns the pastor message of the parish with its last change.</summary>
        /// <returns>ResultArgs containing the message (an empty message and no change when none is saved).</returns>
        Task<ResultArgs> GetMessageAsync();

        /// <summary>Saves the pastor message of the parish.</summary>
        /// <param name="input">The message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveMessageAsync(PastorMessageDTO input);
    }
}
