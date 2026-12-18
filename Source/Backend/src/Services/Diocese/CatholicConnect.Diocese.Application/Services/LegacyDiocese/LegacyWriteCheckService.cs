namespace CatholicConnect.Diocese.Application.Services.LegacyDiocese
{
    /// <summary>
    /// Business-logic implementation of ILegacyWriteCheckService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the business rules applied to a legacy write call after its body passed the validator and before it is forwarded:
    ///   the duplicate school group name (409) and the safe rich text of a training event.
    /// </summary>
    public class LegacyWriteCheckService(ILegacyDioceseReader reader, UserContextData userContext, ILogger<LegacyWriteCheckService> logger): ILegacyWriteCheckService
    {
        #region POST Methods

        /// <summary>
        /// Checks that no other school group of the caller's diocese has the name of the group being saved.
        /// </summary>
        /// <remarks>
        /// Purpose: Answer a duplicate name with a clear 409; the legacy unique index UX_DioceseID_Name ends in a 500 (Inventory D, section 4).
        /// Request Flow: LegacyDioceseForwarder.ForwardAsync() -> LegacyWriteGuard.CheckAsync() -> LegacyWriteCheckService.CheckSchoolGroupNameAsync() -> ILegacyDioceseReader.GetSchoolGroupsAsync().
        /// Validation Details: LegacySchoolGroupSaveDTOValidator or LegacySchoolGroupUpdateDTOValidator passed (the name is not empty).
        /// Business Logic: The groups of the caller's legacy diocese are read through the legacy list action as the diocese's legacy user. The trimmed
        /// name is compared, letter case ignored (the legacy column has a case-insensitive collation), with every group except schoolGroupId. A list that
        /// cannot be read refuses the save with 503, so a duplicate never reaches the legacy API.
        /// Service Interaction: Calls ILegacyDioceseReader.GetSchoolGroupsAsync().
        /// Response Details: Success with "Success"; Conflict with "A School Group With This Name Already Exists." (logged); 503 with "The School System
        /// Is Not Available. Please Try Again Later." when the list cannot be read (logged); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group being saved.</param>
        /// <param name="schoolGroupId">The id of the group being edited, 0 for an insert.</param>
        /// <param name="target">The allowed call (legacy diocese and login).</param>
        /// <returns>ResultArgs with Success when the save may go ahead.</returns>
        public async Task<ResultArgs> CheckSchoolGroupNameAsync(LegacySchoolGroupSaveDTO input, int schoolGroupId, LegacyForwardResult target)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(target);
            var result = new ResultArgs();
            try
            {
                string name = (input.Name ?? string.Empty).Trim();
                var groups = await reader.GetSchoolGroupsAsync(target, CancellationToken.None);
                if (groups is null)
                {
                    AppLogger.LogWarning(logger, null, LegacyDioceseLogMessages.SchoolGroupListUnavailable, userContext.DioceseId);
                    result.StatusCode = DioceseErrorCodes.LegacyApiUnavailable;
                    result.StatusMessage = DioceseMessages.LegacyApiUnavailable;
                }
                else if (groups.Exists(group => group.Id != schoolGroupId && string.Equals(group.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
                {
                    AppLogger.LogWarning(logger, null, LegacyDioceseLogMessages.SchoolGroupNameTaken, userContext.UserId, userContext.DioceseId);
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = LegacyDioceseMessages.SchoolGroupNameExists;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                }
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, LegacyDioceseLogMessages.SchoolGroupListUnavailable, userContext.DioceseId);
                result.StatusCode = DioceseErrorCodes.LegacyApiUnavailable;
                result.StatusMessage = DioceseMessages.LegacyApiUnavailable;
            }
            catch (TaskCanceledException ex)
            {
                AppLogger.LogError(logger, ex, LegacyDioceseLogMessages.SchoolGroupListUnavailable, userContext.DioceseId);
                result.StatusCode = DioceseErrorCodes.LegacyApiUnavailable;
                result.StatusMessage = DioceseMessages.LegacyApiUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, LegacyDioceseLogMessages.SchoolGroupNameCheckFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes the rich-text content of a training event safe before it is forwarded.
        /// </summary>
        /// <remarks>
        /// Purpose: The legacy API stores the content as HTML without any check and shows it to the schools (Inventory E, section 13).
        /// Request Flow: LegacyDioceseForwarder.ForwardAsync() -> LegacyWriteGuard.CheckAsync() -> LegacyWriteCheckService.PrepareTrainingEvent().
        /// Validation Details: LegacyTrainingEventSaveDTOValidator passed (the content holds text once made safe).
        /// Business Logic: Description becomes ConversionHelper.ToSafeRichText(Description): every tag, attribute and link scheme outside the allow-lists
        /// is removed (a script, an event attribute, a javascript: link, a style).
        /// Service Interaction: None.
        /// Response Details: Success with "Success"; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event being saved; its Description is replaced.</param>
        /// <returns>ResultArgs with Success when the save may go ahead.</returns>
        public ResultArgs PrepareTrainingEvent(LegacyTrainingEventSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                input.Description = ConversionHelper.ToSafeRichText(input.Description) ?? string.Empty;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, LegacyDioceseLogMessages.TrainingEventPrepareFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
