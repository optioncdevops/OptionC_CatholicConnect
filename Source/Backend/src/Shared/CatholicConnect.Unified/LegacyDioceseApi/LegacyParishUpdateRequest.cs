namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Body of the legacy CatholicConnectSync/UpdateParish call (owner decision O17): the current values of a linked Catholic Connect parish, written over
    /// its legacy parish after every save of the parish.
    /// </summary>
    public class LegacyParishUpdateRequest: LegacyParishCreateRequest
    {
        /// <summary>Gets or sets the legacy parish id (dbo.LegacyParishXref.LegacyParishId; legacy parish ids are negative).</summary>
        public int LegacyParishId { get; set; }
    }
}
