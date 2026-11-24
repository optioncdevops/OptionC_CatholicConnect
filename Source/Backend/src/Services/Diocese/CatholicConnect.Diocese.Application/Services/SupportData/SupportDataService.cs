namespace CatholicConnect.Diocese.Application.Services.SupportData
{
    /// <summary>
    /// Business-logic implementation of ISupportDataService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Data Acquisition page, refuses a write on a global lookup list before any data is touched, maps the typed procedure outcomes to catalog
    ///   messages and explicit status codes, and logs failures; the diocese and the creator and updater are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class SupportDataService(ISupportDataRepository repository, UserContextData userContext, ILogger<SupportDataService> logger): ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of one Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of the page for the selected node.
        /// Request Flow: SupportDataController.GetSupportData() -> SupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token; the paging, search and sort values are passed on as they arrive.
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The list and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page of rows.</returns>
        public async Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSupportDataListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetSupportDataFailed, query.SupportDataId, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a role.
        /// Request Flow: SupportDataController.GetSupportDataById() -> SupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role of another diocese, a deleted role and an unknown id answer NotFound.
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the row; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>ResultArgs containing the row.</returns>
        public async Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var row = await repository.GetSupportDataByIdAsync(key);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetSupportDataByIdFailed, key.Id, key.SupportDataId, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add button of the User Role list and of the News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists (scripts 159, 162, 164 and 166).
        /// Request Flow: SupportDataController.SaveSupportData() -> SupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists are written: any other list answers Forbidden before data is touched; a duplicate name answers Conflict (the message names the list).
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The list and the name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.SupportDataId is not ((int)SupportDataNode.UserRole or (int)SupportDataNode.NewsCategory or (int)SupportDataNode.EventCategory or (int)SupportDataNode.NewsletterPublication or (int)SupportDataNode.CircularIssuer or (int)SupportDataNode.CircularCategory))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DioceseMessages.SupportDataReadOnly;
                }
                else
                {
                    var saved = await repository.AddSupportDataAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (SupportDataSaveStatus)saved.Result switch
                    {
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, input.SupportDataId switch { (int)SupportDataNode.NewsCategory => DioceseMessages.NewsCategoryNameExists, (int)SupportDataNode.EventCategory => DioceseMessages.EventCategoryNameExists, (int)SupportDataNode.NewsletterPublication => DioceseMessages.NewsletterPublicationNameExists, (int)SupportDataNode.CircularIssuer => DioceseMessages.CircularIssuerNameExists, (int)SupportDataNode.CircularCategory => DioceseMessages.CircularCategoryNameExists, _ => DioceseMessages.SupportDataNameExists }),
                        SupportDataSaveStatus.ReadOnlyList => (ErrorCodes.Forbidden, DioceseMessages.SupportDataReadOnly),
                        SupportDataSaveStatus.InUse or SupportDataSaveStatus.SystemRole or SupportDataSaveStatus.NotFound or SupportDataSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveSupportDataFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of the User Role list and of the News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists.
        /// Request Flow: SupportDataController.UpdateSupportData() -> SupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists are written (Forbidden otherwise); a global role, system category, system publication or system issuer answers Forbidden, a row of another diocese or an unknown id NotFound, a duplicate name Conflict.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The list, the row and the name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSupportDataAsync(SupportDataUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.SupportDataId is not ((int)SupportDataNode.UserRole or (int)SupportDataNode.NewsCategory or (int)SupportDataNode.EventCategory or (int)SupportDataNode.NewsletterPublication or (int)SupportDataNode.CircularIssuer or (int)SupportDataNode.CircularCategory))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DioceseMessages.SupportDataReadOnly;
                }
                else
                {
                    var saved = await repository.UpdateSupportDataAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SupportDataSaveStatus)saved.Result switch
                    {
                        SupportDataSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        SupportDataSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, input.SupportDataId switch { (int)SupportDataNode.NewsCategory => DioceseMessages.NewsCategoryNameExists, (int)SupportDataNode.EventCategory => DioceseMessages.EventCategoryNameExists, (int)SupportDataNode.NewsletterPublication => DioceseMessages.NewsletterPublicationNameExists, (int)SupportDataNode.CircularIssuer => DioceseMessages.CircularIssuerNameExists, (int)SupportDataNode.CircularCategory => DioceseMessages.CircularCategoryNameExists, _ => DioceseMessages.SupportDataNameExists }),
                        SupportDataSaveStatus.SystemRole => (ErrorCodes.Forbidden, input.SupportDataId switch { (int)SupportDataNode.NewsCategory or (int)SupportDataNode.EventCategory or (int)SupportDataNode.CircularCategory => DioceseMessages.SystemNewsCategoryReadOnly, (int)SupportDataNode.NewsletterPublication => DioceseMessages.SystemNewsletterPublicationReadOnly, (int)SupportDataNode.CircularIssuer => DioceseMessages.SystemCircularIssuerReadOnly, _ => DioceseMessages.SystemRoleReadOnly }),
                        SupportDataSaveStatus.ReadOnlyList => (ErrorCodes.Forbidden, DioceseMessages.SupportDataReadOnly),
                        SupportDataSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateSupportDataFailed, input.Id, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the User Role list and of the News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists.
        /// Request Flow: SupportDataController.DeleteSupportData() -> SupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category lists are written (Forbidden otherwise); a global role, system category, system publication or system issuer answers Forbidden, a row of another diocese or an unknown id NotFound, a role held by a live account or a category, publication or issuer used by a live news item, event, newsletter or circular Conflict.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (key.SupportDataId is not ((int)SupportDataNode.UserRole or (int)SupportDataNode.NewsCategory or (int)SupportDataNode.EventCategory or (int)SupportDataNode.NewsletterPublication or (int)SupportDataNode.CircularIssuer or (int)SupportDataNode.CircularCategory))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DioceseMessages.SupportDataReadOnly;
                }
                else
                {
                    var deleted = await repository.DeleteSupportDataAsync(key);
                    (result.StatusCode, result.StatusMessage) = (SupportDataSaveStatus)deleted.Result switch
                    {
                        SupportDataSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        SupportDataSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SupportDataSaveStatus.SystemRole => (ErrorCodes.Forbidden, key.SupportDataId switch { (int)SupportDataNode.NewsCategory or (int)SupportDataNode.EventCategory or (int)SupportDataNode.CircularCategory => DioceseMessages.SystemNewsCategoryReadOnly, (int)SupportDataNode.NewsletterPublication => DioceseMessages.SystemNewsletterPublicationReadOnly, (int)SupportDataNode.CircularIssuer => DioceseMessages.SystemCircularIssuerReadOnly, _ => DioceseMessages.SystemRoleReadOnly }),
                        SupportDataSaveStatus.ReadOnlyList => (ErrorCodes.Forbidden, DioceseMessages.SupportDataReadOnly),
                        SupportDataSaveStatus.InUse => (ErrorCodes.Conflict, key.SupportDataId switch { (int)SupportDataNode.NewsCategory => DioceseMessages.NewsCategoryInUse, (int)SupportDataNode.EventCategory => DioceseMessages.EventCategoryInUse, (int)SupportDataNode.NewsletterPublication => DioceseMessages.NewsletterPublicationInUse, (int)SupportDataNode.CircularIssuer => DioceseMessages.CircularIssuerInUse, (int)SupportDataNode.CircularCategory => DioceseMessages.CircularCategoryInUse, _ => DioceseMessages.RoleInUse }),
                        SupportDataSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteSupportDataFailed, key.Id, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
