namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// What a RunCfrSync call pushes (the @Scope parameter of ParishAcutis.usp_CfrSync_Manage ActionId 3), always inside one <see cref="CfrSyncKind"/>. The values are fixed; the JSON name or the number is accepted.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CfrSyncScope
    {
        /// <summary>Every entity of the kind.</summary>
        All = 1,

        /// <summary>One organisation (the entity id): the Diocese kind pushes the diocese and its users; the Parish kind pushes the parish, its missions and the users of both.</summary>
        One = 2,

        /// <summary>Only the entities of the kind whose latest push failed or was skipped.</summary>
        FailedOnly = 3,

        /// <summary>One entity (RetryCfrSyncRow only; RunCfrSync refuses it).</summary>
        Row = 4
    }
}
