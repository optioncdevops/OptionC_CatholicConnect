namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// The result of one legacy sync of a queue row (owner decision O18): it tells the background worker whether to end the row or try it again later.
    /// </summary>
    public enum LegacySyncOutcome
    {
        /// <summary>The legacy system confirmed the copy: the row ends.</summary>
        Done = 1,

        /// <summary>Nothing is to be copied (deleted or mission parish, unlinked diocese, no administrator e-mail, no link to delete): the row ends.</summary>
        Skipped = 2,

        /// <summary>The legacy system refused, failed or could not be reached: the row is tried again later.</summary>
        Failed = 3
    }
}
