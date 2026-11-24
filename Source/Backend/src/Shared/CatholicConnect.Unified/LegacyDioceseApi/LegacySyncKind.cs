namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// What a row of dbo.LegacySyncQueue asks the background worker to copy to the legacy OptionC database (owner decision O18, script 157). Shared because
    /// the ParishAcutis API and the DPCommon library (Diocese and Parish APIs) both add rows; the stored values are fixed (CK_LegacySyncQueue_Kind).
    /// </summary>
    public enum LegacySyncKind
    {
        /// <summary>A diocese: its legacy diocese is updated when linked, else created (with a random administrator password).</summary>
        Diocese = 1,

        /// <summary>A parish: its legacy parish is updated when linked, else created when its diocese is linked.</summary>
        Parish = 2,

        /// <summary>A deleted diocese: its legacy diocese is soft-deleted.</summary>
        DioceseDelete = 3,

        /// <summary>A deleted parish: its legacy parish is soft-deleted.</summary>
        ParishDelete = 4
    }
}
