namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the outcome row of the transfer action of Diocese.usp_PastorTransfer_Manage to the HTTP status and the catalog message of the answer, so every refusal
    /// of a transfer says the same thing for the same code and names the person the code is about.
    /// </summary>
    public static class PastorTransferStatusMap
    {
        /// <summary>
        /// Describes one outcome of a transfer.
        /// </summary>
        /// <param name="outcome">The outcome row of the procedure: the number of people moved, or a negative code with the person it is about.</param>
        /// <returns>The status code and the status message of the answer.</returns>
        public static (int StatusCode, string StatusMessage) Describe(PastorTransferOutcomeResult outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            return outcome.Result >= 0
                ? (ErrorCodes.Success, outcome.Result == 0 ? DioceseMessages.TransferNoChanges : DioceseMessages.TransferSucceeded)
                : (PastorTransferStatus)outcome.Result switch
                {
                    PastorTransferStatus.PersonInvalid => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.TransferPersonInvalid, outcome.ErrorUserId ?? 0)),
                    PastorTransferStatus.PersonRepeated => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.TransferPersonRepeated, outcome.ErrorUserId ?? 0)),
                    PastorTransferStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.TransferRoleInvalid),
                    PastorTransferStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.TransferParishInvalid),
                    PastorTransferStatus.PastorConflict => (ErrorCodes.UnprocessableEntity, DioceseMessages.TransferPastorConflict),
                    PastorTransferStatus.NoMoves => (ErrorCodes.UnprocessableEntity, DioceseMessages.TransferNoMoves),
                    PastorTransferStatus.Collided => (ErrorCodes.Conflict, DioceseMessages.TransferCollided),
                    PastorTransferStatus.ClusterInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.TransferClusterInvalid),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
        }
    }
}
