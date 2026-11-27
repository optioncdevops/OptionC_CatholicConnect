namespace CatholicConnect.Diocese.Infrastructure.Models.Output.LegacyDiocese
{
    /// <summary>
    /// The link of the signed-in account to the legacy school system (owner decision O17): the legacy diocese of its diocese (dbo.LegacyDioceseXref) and
    /// the account's OWN legacy login (dbo.LegacyUserXref), the legacy identity its calls to the legacy API are made as. Mapped by Dapper from
    /// Diocese.usp_LegacyLink_Get (script 156). None of these values is a secret, but they stay on the server: they are never sent to the browser.
    /// </summary>
    public class LegacyDioceseLinkResult
    {
        /// <summary>Gets or sets the legacy diocese id (the DioceseID and OrgId claims of the legacy token and the forced dioceseId of every call).</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the account's own legacy login the calls are made as (the UserId and SiteLoginID claims and the forced siteLoginId of every call),
        /// or null when it has none in use for this legacy diocese yet.
        /// </summary>
        public int? LegacySiteLoginId { get; set; }

        /// <summary>Gets or sets a value indicating whether the account's legacy login must be created or brought up to date before the call.</summary>
        public bool UserSyncDue { get; set; }
    }
}
