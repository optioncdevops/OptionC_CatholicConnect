namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The tenant a report is limited to. Each value names the claim of the signed-in user's token that gives the scope: a report runs only for a
    /// user whose token carries that claim, and its query always receives the claim's value, never a value from the request. The numbers are part
    /// of the API contract; never renumber them.
    /// </summary>
    public enum ReportScope
    {
        /// <summary>The user's diocese (DioceseId claim); the query receives @DioceseId.</summary>
        Diocese = 1,

        /// <summary>The user's parish (ParishId claim, written by the Parish service); the query receives @ParishId.</summary>
        Parish = 2,

        /// <summary>The user's organisation (OrganizationId claim, written by the Donor service); the query receives @OrganizationId.</summary>
        Organization = 3
    }
}
