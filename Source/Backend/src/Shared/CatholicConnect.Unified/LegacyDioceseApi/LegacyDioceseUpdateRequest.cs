namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Body of the legacy CatholicConnectSync/UpdateDiocese call (owner decision O17): the current name, address and closed state of a linked Catholic
    /// Connect diocese, written over its legacy diocese after every save of the diocese.
    /// </summary>
    public class LegacyDioceseUpdateRequest: LegacyDioceseBaseRequest
    {
        /// <summary>Gets or sets the legacy diocese id (dbo.LegacyDioceseXref.LegacyDioceseId).</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese is closed (the legacy IsDioceseClosed).</summary>
        public bool IsClosed { get; set; }
    }
}
