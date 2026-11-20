namespace CatholicConnect.Donor.Infrastructure.Interfaces.EventShare
{
    /// <summary>
    /// Data access of event sharing (Donor.usp_EventShare_Manage). The caller, his organisation and his role are always those of
    /// UserContextData; a token reaches the database only as its SHA-256 hash.
    /// </summary>
    public interface IEventShareRepository
    {
        /// <summary>
        /// Returns the event and the caller's joined groups of its organisation where the event is not shared yet.
        /// </summary>
        /// <param name="key">The event.</param>
        /// <returns>The picker, or null when the caller may not share the event.</returns>
        Task<ShareGroupPickerResult?> GetGroupsAsync(EventShareKeyDTO key);

        /// <summary>
        /// Returns one page of the shares in the caller's joined, subscribed groups.
        /// </summary>
        /// <param name="query">Paging, search, sort and the optional group.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<GroupSharedEventResult>> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query);

        /// <summary>
        /// Stores the links of a social or e-mail share.
        /// </summary>
        /// <param name="input">The event, the channel and the hashed links.</param>
        /// <returns>The outcome row.</returns>
        Task<ShareLinkSaveResult> CreateLinksAsync(ShareLinkSaveDTO input);

        /// <summary>
        /// Shares the event in groups of the caller.
        /// </summary>
        /// <param name="input">The event, the groups and the description.</param>
        /// <returns>The outcome and one row per group.</returns>
        Task<ShareGroupsSaveResult> ShareToGroupsAsync(ShareGroupsDTO input);

        /// <summary>
        /// Returns the event and organisation names of a valid link.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token (64 hexadecimal characters).</param>
        /// <returns>The names, or null when the link is not valid.</returns>
        Task<ShareResolveResult?> ResolveAsync(string tokenHash);

        /// <summary>
        /// Accepts a link for the caller: the referral and the membership of the event's organisation.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token (64 hexadecimal characters).</param>
        /// <returns>The outcome row.</returns>
        Task<ShareAcceptResult> AcceptAsync(string tokenHash);
    }
}
