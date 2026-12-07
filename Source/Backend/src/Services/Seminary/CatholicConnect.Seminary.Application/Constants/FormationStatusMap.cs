namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the codes of Formation (the Result of Seminary.usp_Formation_Manage, the ProposeBlock of a grid row and the CheckType of a check) to status codes and user-facing texts, so
    /// FormationService stays short.
    /// </summary>
    public static class FormationStatusMap
    {
        /// <summary>
        /// Describes the outcome of a Formation action: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="successCode">The status code of a success (Created for a POST that adds a row, otherwise Success).</param>
        /// <param name="successMessage">The message of a success.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, int successCode, string successMessage)
        {
            return outcome switch
            {
                > 0 => (successCode, successMessage),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SeminarianLimits.ResultChangeNotPossible => (ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusChangeNotPossible),
                SeminarianLimits.ResultDateInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid),
                SeminarianLimits.ResultDecisionsRequired => (ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired),
                FormationLimits.ResultNotHisFormator => (ErrorCodes.Forbidden, SeminaryMessages.ProposeNotYours),
                FormationLimits.ResultMoveNotPossible => (ErrorCodes.UnprocessableEntity, SeminaryMessages.MoveNotPossible),
                FormationLimits.ResultCheckNotMet => (ErrorCodes.UnprocessableEntity, SeminaryMessages.CheckNotMet),
                FormationLimits.ResultYearLevelInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.YearLevelNotOfStage),
                FormationLimits.ResultNotAFormator => (ErrorCodes.UnprocessableEntity, SeminaryMessages.FormatorRequired),
                FormationLimits.ResultAdminRequired => (ErrorCodes.Forbidden, SeminaryMessages.AdminRequired),
                FormationLimits.ResultDirectorConflict => (ErrorCodes.UnprocessableEntity, SeminaryMessages.DirectorConflict),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }

        /// <summary>
        /// Gives the tooltip of a closed Propose Next Stage button.
        /// </summary>
        /// <param name="block">The ProposeBlock of the row.</param>
        /// <returns>The text, or null when the caller can propose.</returns>
        public static string? ProposeReason(int block)
        {
            return block switch
            {
                FormationLimits.BlockNotHisFormator => SeminaryMessages.ProposeNotYours,
                FormationLimits.BlockOnLeave => SeminaryMessages.ProposeOnLeave,
                FormationLimits.BlockLastStage => SeminaryMessages.ProposeLastStage,
                FormationLimits.BlockMinorPathway => SeminaryMessages.ProposeMinorPathway,
                FormationLimits.BlockPending => SeminaryMessages.ProposePending,
                FormationLimits.BlockNoEvaluation => SeminaryMessages.ProposeNeedsEvaluation,
                _ => null,
            };
        }

        /// <summary>
        /// Gives the label of a check of a move.
        /// </summary>
        /// <param name="checkType">The CheckType of the check.</param>
        /// <returns>The label.</returns>
        public static string CheckLabel(int checkType)
        {
            return checkType switch
            {
                FormationLimits.CheckPhilosophy => SeminaryMessages.CheckPhilosophyLabel,
                FormationLimits.CheckTheology => SeminaryMessages.CheckTheologyLabel,
                FormationLimits.CheckDiaconate => SeminaryMessages.CheckDiaconateLabel,
                _ => SeminaryMessages.CheckEvaluationLabel,
            };
        }
    }
}
