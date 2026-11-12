namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyTransfer
{
    /// <summary>
    /// Input DTO of the Transfer Family dialog: the family, the target parish of the diocese, one of its mission parishes, and the pastor's feedback. The
    /// diocese and the current parish come from the token. Bound from the JSON body of FamilyTransferController.TransferFamily.
    /// </summary>
    public class FamilyTransferDTO
    {
        /// <summary>
        /// Gets or sets the family to transfer (Parish.Family.Id).
        /// </summary>
        public int FamilyId { get; set; }

        /// <summary>
        /// Gets or sets the target parish (a main parish of the diocese).
        /// </summary>
        public int ToParishId { get; set; }

        /// <summary>
        /// Gets or sets the target mission parish (one of the target parish), or null.
        /// </summary>
        public int? ToMissionParishId { get; set; }

        /// <summary>
        /// Gets or sets the pastor's feedback (required).
        /// </summary>
        public string PastorFeedback { get; set; } = string.Empty;
    }
}
