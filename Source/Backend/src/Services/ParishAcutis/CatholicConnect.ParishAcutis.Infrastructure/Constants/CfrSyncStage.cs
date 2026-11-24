namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The push order of the source rows (the Stage column of ParishAcutis.vw_CfrSyncSource): organisations first, then their users. The Diocese kind holds the stages 1 and 4, the Parish kind 2, 3 and 5.
    /// </summary>
    public enum CfrSyncStage
    {
        /// <summary>A diocese.</summary>
        Diocese = 1,

        /// <summary>A main parish.</summary>
        Parish = 2,

        /// <summary>A mission parish.</summary>
        Mission = 3,

        /// <summary>A user of a diocese.</summary>
        DioceseUser = 4,

        /// <summary>A user of a parish or of a mission.</summary>
        ParishUser = 5
    }
}
