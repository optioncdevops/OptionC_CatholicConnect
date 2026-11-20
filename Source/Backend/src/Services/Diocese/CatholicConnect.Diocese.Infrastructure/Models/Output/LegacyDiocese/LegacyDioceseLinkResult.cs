namespace CatholicConnect.Diocese.Infrastructure.Models.Output.LegacyDiocese
{
    /// <summary>
    /// The link of a diocese to the legacy school system (dbo.Diocese.LegacyDioceseId and LegacyUserId, owner decision O15): the legacy identity
    /// every call to the legacy API is made as for that diocese. Mapped by Dapper from Diocese.usp_LegacyLink_Get. None of these values is a secret,
    /// but they stay on the server: they are never sent to the browser.
    /// </summary>
    public class LegacyDioceseLinkResult
    {
        /// <summary>Gets or sets the legacy diocese id (the DioceseID and OrgId claims of the legacy token and the forced dioceseId of every call).</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>Gets or sets the legacy user the calls are made as (the UserId and SiteLoginID claims and the forced siteLoginId of every call).</summary>
        public int LegacyUserId { get; set; }
    }
}
