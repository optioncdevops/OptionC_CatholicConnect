namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyTransfer
{
    /// <summary>
    /// One target of the Transfer Family dialog (Parish.usp_FamilyTransfer_Manage ActionId 2): a main parish of the diocese (MainParishId null) or a mission parish
    /// with its main parish.
    /// </summary>
    public class TransferTargetResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the main parish of a mission parish, or null for a main parish.</summary>
        public int? MainParishId { get; set; }
    }

    /// <summary>
    /// One transfer of a family (Parish.usp_FamilyTransfer_Manage ActionId 3): the Family History page.
    /// </summary>
    public class FamilyTransferHistoryResult
    {
        /// <summary>Gets or sets the transfer identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the family came from.</summary>
        public string FromParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mission parish the family came from, or null.</summary>
        public string? FromMissionParishName { get; set; }

        /// <summary>Gets or sets the parish the family went to.</summary>
        public string ToParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mission parish the family went to, or null.</summary>
        public string? ToMissionParishName { get; set; }

        /// <summary>Gets or sets when the transfer happened (UTC).</summary>
        public DateTime TransferredAt { get; set; }

        /// <summary>Gets or sets the pastor's feedback.</summary>
        public string PastorFeedback { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of a transfer (Parish.usp_FamilyTransfer_Manage ActionId 1).
    /// </summary>
    public class FamilyTransferSaveResult
    {
        /// <summary>Gets or sets the result: a FamilyTransferStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of a transfer.
    /// </summary>
    public enum FamilyTransferStatus
    {
        /// <summary>The family code is used by a family of the target parish.</summary>
        CodeExists = -99,

        /// <summary>A member code is used by a member of the target parish.</summary>
        MemberCodeExists = -13,

        /// <summary>The target parish is not a main parish of the diocese.</summary>
        ParishInvalid = -7,

        /// <summary>The mission parish is not one of the target parish.</summary>
        MissionParishInvalid = -5,

        /// <summary>The family does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
