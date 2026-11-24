namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The kind of entity a CFR sync row is (the @EntityTypeId parameter of ParishAcutis.usp_CfrSync_Manage; the EntityType column of ParishAcutis.CfrSyncAudit holds the name).
    /// The values are fixed; the JSON name or the number is accepted. Diocese and DioceseUser belong to the Diocese kind; Parish, Mission and ParishUser to the Parish kind.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CfrSyncEntityType
    {
        /// <summary>A diocese (dbo.Diocese.Id).</summary>
        Diocese = 1,

        /// <summary>A main parish (dbo.Parish.Id with no main parish).</summary>
        Parish = 2,

        /// <summary>A mission parish (dbo.Parish.Id with a main parish).</summary>
        Mission = 3,

        /// <summary>A user with Diocese portal access who belongs to a diocese (dbo.UserDetails.Id).</summary>
        DioceseUser = 4,

        /// <summary>A user with Parish portal access who belongs to a parish or mission parish (dbo.UserDetails.Id).</summary>
        ParishUser = 5
    }
}
