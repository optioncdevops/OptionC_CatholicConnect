namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The display names of the ministry kinds used inside messages and log texts (Title Case, singular).
    /// </summary>
    public static class MinistryKindNames
    {
        /// <summary>
        /// Returns the display name of a ministry kind.
        /// </summary>
        /// <param name="kind">The kind of body.</param>
        /// <returns>Association, Council, Commission or Community.</returns>
        public static string Of(MinistryKind kind)
        {
            return kind switch
            {
                MinistryKind.Association => "Association",
                MinistryKind.Council => "Council",
                MinistryKind.Commission => "Commission",
                MinistryKind.Community => "Community",
                _ => "Record"
            };
        }
    }
}
