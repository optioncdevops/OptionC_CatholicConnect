namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of a journal change (the Result column): the new identifier for an add (0 when the entry is empty), 1 or 0 for a delete.
    /// </summary>
    public class JournalSaveResult
    {
        /// <summary>Gets or sets the outcome value.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// One entry of the caller's prayer journal.
    /// </summary>
    public class JournalEntryResult
    {
        /// <summary>Gets or sets the entry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the text of the entry.</summary>
        public string Entry { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the entry.</summary>
        public DateTime EntryDate { get; set; }

        /// <summary>Gets or sets when the entry was saved.</summary>
        public DateTime CreatedAt { get; set; }
    }
}
