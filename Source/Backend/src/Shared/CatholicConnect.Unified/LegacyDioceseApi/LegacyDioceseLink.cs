namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// The legacy ids of a diocese answered by the legacy CatholicConnectSync/CreateDiocese call: the legacy diocese (stored as dbo.LegacyDioceseXref) and the
    /// administrator's own legacy login (stored as the administrator's dbo.LegacyUserXref row, owner decision O17).
    /// </summary>
    public class LegacyDioceseLink: LegacyUserLink
    {
        /// <summary>Gets or sets the legacy diocese id.</summary>
        public int LegacyDioceseId { get; set; }
    }
}
