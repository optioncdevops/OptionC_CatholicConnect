namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The status of an entity, read from the latest non-dry audit row (the @StatusId parameter of ParishAcutis.usp_CfrSync_Manage ActionId 2). The values are fixed; the JSON name or the number is accepted.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CfrSyncStatus
    {
        /// <summary>The latest push was accepted by CFR.</summary>
        Synced = 1,

        /// <summary>The latest push was refused by CFR or could not be made.</summary>
        Failed = 2,

        /// <summary>The latest push was not made on purpose (a parent not synced, or data missing).</summary>
        Skipped = 3,

        /// <summary>The entity was never pushed.</summary>
        NotSynced = 4
    }
}
