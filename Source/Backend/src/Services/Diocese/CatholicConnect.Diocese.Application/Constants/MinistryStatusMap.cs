namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the outcome of a ministry write (the Result and ErrorRow of Diocese.usp_Ministry_Manage) to a status code and a user-facing message, so MinistryService stays short.
    /// </summary>
    public static class MinistryStatusMap
    {
        /// <summary>
        /// Describes the outcome of an add: a positive result is the new id (Created), anything else is a refusal.
        /// </summary>
        /// <param name="kind">The kind of body (named in the duplicate message).</param>
        /// <param name="outcome">The outcome row of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeAdd(MinistryKind kind, MinistryOutcomeResult outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            return outcome.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : Refusal(kind, outcome);
        }

        /// <summary>
        /// Describes the outcome of an update: 1 is done, 0 is not found, anything else is a refusal.
        /// </summary>
        /// <param name="kind">The kind of body (named in the duplicate message).</param>
        /// <param name="outcome">The outcome row of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeUpdate(MinistryKind kind, MinistryOutcomeResult outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            return outcome.Result == (int)MinistrySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : Refusal(kind, outcome);
        }

        /// <summary>
        /// Describes the outcome of a delete: 1 is done, 0 is not found.
        /// </summary>
        /// <param name="outcome">The outcome row of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeDelete(MinistryOutcomeResult outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            return (MinistrySaveStatus)outcome.Result switch
            {
                MinistrySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                MinistrySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MinistrySaveStatus.HasActivityOrMinutes => (ErrorCodes.Conflict, DioceseMessages.MinistryHasActivityOrMinutes),
                MinistrySaveStatus.NameExists or MinistrySaveStatus.MemberNotOfBody or MinistrySaveStatus.Collided or MinistrySaveStatus.MemberRepeated or MinistrySaveStatus.BodyInactive
                    or MinistrySaveStatus.ExitInvalid or MinistrySaveStatus.ExitBeforeJoining or MinistrySaveStatus.JoinedBeforeEstablished or MinistrySaveStatus.RoleInvalid
                    or MinistrySaveStatus.PersonInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
            };
        }

        /// <summary>
        /// Describes a refused add or update.
        /// </summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="outcome">The outcome row of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Refusal(MinistryKind kind, MinistryOutcomeResult outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            int row = outcome.ErrorRow ?? 0;
            return (MinistrySaveStatus)outcome.Result switch
            {
                MinistrySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MinistrySaveStatus.NameExists => (ErrorCodes.Conflict, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryNameExists, MinistryKindNames.Of(kind))),
                MinistrySaveStatus.PersonInvalid => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberPersonInvalid, row)),
                MinistrySaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberRoleInvalid, row)),
                MinistrySaveStatus.JoinedBeforeEstablished => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberJoinedBeforeEstablished, row)),
                MinistrySaveStatus.ExitBeforeJoining => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberExitBeforeJoining, row)),
                MinistrySaveStatus.ExitInvalid => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberExitInvalid, row)),
                MinistrySaveStatus.MemberRepeated => (ErrorCodes.UnprocessableEntity, string.Format(CultureInfo.InvariantCulture, DioceseMessages.MinistryMemberRepeated, row)),
                MinistrySaveStatus.MemberNotOfBody => (ErrorCodes.UnprocessableEntity, DioceseMessages.MinistryMemberNotOfBody),
                MinistrySaveStatus.BodyInactive => (ErrorCodes.UnprocessableEntity, DioceseMessages.MinistryBodyInactive),
                MinistrySaveStatus.Collided => (ErrorCodes.Conflict, DioceseMessages.MinistryCollided),
                MinistrySaveStatus.HasActivityOrMinutes => (ErrorCodes.Conflict, DioceseMessages.MinistryHasActivityOrMinutes),
                MinistrySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }
    }
}
