namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The two CFR sync pages: each has its own endpoints, menu right and CFR identity (client id and secret). The values are fixed (the @Kind parameter of ParishAcutis.usp_CfrSync_Manage).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CfrSyncKind
    {
        /// <summary>The Diocese page: the entity types Diocese and DioceseUser, pushed with the Diocese identity.</summary>
        Diocese = 1,

        /// <summary>The Parish page: the entity types Parish, Mission and ParishUser, pushed with the Parish identity.</summary>
        Parish = 2
    }

    /// <summary>
    /// Which entity types and push stages belong to which <see cref="CfrSyncKind"/>.
    /// </summary>
    public static class CfrSyncKinds
    {
        /// <summary>
        /// Tells whether an entity type belongs to a kind.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <param name="entityType">The entity type.</param>
        /// <returns>True for Diocese and DioceseUser in the Diocese kind, and for Parish, Mission and ParishUser in the Parish kind.</returns>
        public static bool Includes(CfrSyncKind kind, CfrSyncEntityType entityType)
        {
            bool dioceseSide = entityType is CfrSyncEntityType.Diocese or CfrSyncEntityType.DioceseUser;
            bool dioceseKind = kind == CfrSyncKind.Diocese;
            return Enum.IsDefined(entityType) && dioceseKind == dioceseSide;
        }

        /// <summary>
        /// Gets the kind (and so the CFR identity) of a push stage.
        /// </summary>
        /// <param name="stage">The stage of a source row (1 to 5).</param>
        /// <returns>The Diocese kind for the stages 1 and 4, the Parish kind for the others.</returns>
        public static CfrSyncKind OfStage(int stage)
        {
            return stage is (int)CfrSyncStage.Diocese or (int)CfrSyncStage.DioceseUser ? CfrSyncKind.Diocese : CfrSyncKind.Parish;
        }
    }
}
