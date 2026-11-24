namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The result values of Diocese.usp_BishopMessage_Manage for the save (ActionId 2) and the restore (ActionId 5).
    /// </summary>
    public static class BishopMessageProcedureResult
    {
        /// <summary>
        /// The message was saved or restored and a new version was written (save 1, restore 1).
        /// </summary>
        public const int Done = 1;

        /// <summary>
        /// Save: the text is the same as the current one, so no version was written. Restore: the version was not found.
        /// </summary>
        public const int UnchangedOrNotFound = 2;

        /// <summary>
        /// Another administrator saved a newer version than the one the caller saw.
        /// </summary>
        public const int Conflict = 3;

        /// <summary>
        /// Restore: the chosen version is already the current text, so nothing changed.
        /// </summary>
        public const int AlreadyCurrent = 4;
    }
}
