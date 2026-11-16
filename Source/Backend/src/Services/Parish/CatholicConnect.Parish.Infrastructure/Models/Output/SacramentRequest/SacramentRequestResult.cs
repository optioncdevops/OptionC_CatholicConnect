namespace CatholicConnect.Parish.Infrastructure.Models.Output.SacramentRequest
{
    /// <summary>
    /// One register request of the parish (Parish.usp_SacramentRequest_Manage ActionId 3): the request, the code and the person of the entry, and who asked and
    /// who decided.
    /// </summary>
    public class SacramentRequestResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the register (1 baptism, 2 eucharist, 3 confirmation, 4 matrimony, 5 funeral).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the identifier of the entry.</summary>
        public int EntryId { get; set; }

        /// <summary>Gets or sets the code of the entry, or null when the entry was deleted.</summary>
        public string? EntryCode { get; set; }

        /// <summary>Gets or sets the person of the entry (the couple for matrimony), or null when the entry was deleted.</summary>
        public string? PersonName { get; set; }

        /// <summary>Gets or sets what is asked for (1 certificate, 2 correction).</summary>
        public byte RequestFor { get; set; }

        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (1 requested, 2 approved, 3 rejected).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets the name of the requester.</summary>
        public string? RequestedByName { get; set; }

        /// <summary>Gets or sets when the request was decided (UTC), or null.</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the name of the decider, or null.</summary>
        public string? DecidedByName { get; set; }

        /// <summary>Gets or sets the note of the decision, or null.</summary>
        public string? DecisionNote { get; set; }
    }

    /// <summary>
    /// One of the signed-in user's own register requests (Parish.usp_SacramentRequest_Manage ActionId 4, decision P60): the columns of SacramentRequestResult and, for
    /// an approved request, the entry's current values (the corrected entry); every entry value is null for a pending or rejected request or a deleted entry.
    /// </summary>
    public class MySacramentRequestResult: SacramentRequestResult
    {
        /// <summary>Gets or sets the date of the entry (the baptism, eucharist, confirmation, marriage or burial date), or null.</summary>
        public DateTime? EntryDate { get; set; }

        /// <summary>Gets or sets the place of the entry, or null.</summary>
        public string? EntryPlace { get; set; }

        /// <summary>Gets or sets the minister of the entry, or null.</summary>
        public string? EntryMinister { get; set; }

        /// <summary>Gets or sets the book number of the entry, or null.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the page of the book, or null.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number in the book, or null.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the notations of the entry, or null.</summary>
        public string? Notations { get; set; }

        /// <summary>Gets or sets when the entry was last changed (UTC), or null.</summary>
        public DateTime? EntryUpdatedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the entry was changed after the request was made (an approved correction done).</summary>
        public bool EntryChanged { get; set; }
    }

    /// <summary>
    /// The outcome row of the insert and decide actions.
    /// </summary>
    public class SacramentRequestSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an insert (positive), 1 after a decision, or a SacramentRequestSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the request procedure.
    /// </summary>
    public enum SacramentRequestSaveStatus
    {
        /// <summary>The request was already approved or rejected.</summary>
        AlreadyDecided = -98,

        /// <summary>An open request exists for the entry.</summary>
        OpenExists = -97,

        /// <summary>Not found (the entry or the request is not of the parish, or not of the caller's family).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
