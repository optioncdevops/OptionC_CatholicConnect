namespace CatholicConnect.Parish.Application.Services.StoreCategory
{
    /// <summary>
    /// Business-logic implementation of IStoreCategoryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Virtual Store categories (the staff of the parish, Read/Write on the feature), maps the typed procedure outcomes to catalog
    ///   messages and explicit status codes, and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreCategoryService(IStoreCategoryRepository repository, UserContextData userContext, ILogger<StoreCategoryService> logger): IStoreCategoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Categories tab.
        /// Request Flow: StoreCategoryController.GetStoreCategories() -> StoreCategoryService.GetStoreCategoriesAsync() -> IStoreCategoryRepository.GetListAsync().
        /// Validation Details: StoreCategoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreCategoryRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStoreCategoriesAsync(StoreCategoryQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one category of the parish with the number of its items.
        /// </summary>
        /// <remarks>
        /// Purpose: The category form.
        /// Request Flow: StoreCategoryController.GetStoreCategory() -> StoreCategoryService.GetStoreCategoryAsync() -> IStoreCategoryRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A category of another parish is not found.
        /// Repository Interaction: Calls IStoreCategoryRepository.GetByIdAsync().
        /// Response Details: Success with the category; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs containing the category.</returns>
        public async Task<ResultArgs> GetStoreCategoryAsync(int id)
        {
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
                    var category = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = category;
                    (result.StatusCode, result.StatusMessage) = category is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories in use.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the item form.
        /// Request Flow: StoreCategoryController.GetStoreCategoryOptions() -> StoreCategoryService.GetStoreCategoryOptionsAsync() -> IStoreCategoryRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The live categories in use of the parish.
        /// Repository Interaction: Calls IStoreCategoryRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the categories; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the categories.</returns>
        public async Task<ResultArgs> GetStoreCategoryOptionsAsync()
        {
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a category to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: StoreCategoryController.SaveStoreCategory() -> StoreCategoryService.AddStoreCategoryAsync() -> IStoreCategoryRepository.AddAsync().
        /// Validation Details: StoreCategoryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure trims the name and refuses a name the parish already uses; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreCategoryRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound (the parish is gone); Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddStoreCategoryAsync(StoreCategoryDTO input)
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
                else
                {
                    var saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((StoreSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreCategoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: StoreCategoryController.UpdateStoreCategory() -> StoreCategoryService.UpdateStoreCategoryAsync() -> IStoreCategoryRepository.UpdateAsync().
        /// Validation Details: StoreCategoryUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses a name another category uses; setting In Use to No hides the category and its items from the members; maps the
        /// procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreCategoryRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully.", or "Activated Successfully." / "Deactivated Successfully." when the status changed; UnAuthorized; NotFound; Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreCategoryAsync(StoreCategoryUpdateDTO input)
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
                else
                {
                    var before = await repository.GetByIdAsync(input.Id);
                    var saved = await repository.UpdateAsync(input);
                    string doneMessage = before is null || before.IsInUse == input.IsInUse ? ErrorMessages.UpdatedSuccessfully : input.IsInUse ? ParishMessages.StoreMasterActivated : ParishMessages.StoreMasterDeactivated;
                    (result.StatusCode, result.StatusMessage) = saved.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, doneMessage) : MapRefusal((StoreSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreCategoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the parish that holds no item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Categories tab.
        /// Request Flow: StoreCategoryController.DeleteStoreCategory() -> StoreCategoryService.DeleteStoreCategoryAsync() -> IStoreCategoryRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A category that holds any item, an archived one included, is refused (set In Use to No instead); maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreCategoryRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (the category holds items); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteStoreCategoryAsync(int id)
        {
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
                    var status = id > 0 ? (StoreSaveStatus)(await repository.DeleteAsync(id)).Result : StoreSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteStoreCategoryFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_StoreCategory_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(StoreSaveStatus status)
        {
            return status switch
            {
                StoreSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                StoreSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.StoreCategoryNameExists),
                StoreSaveStatus.CategoryInvalid => (ErrorCodes.Conflict, ParishMessages.StoreCategoryHasItems),
                StoreSaveStatus.SystemUnit or StoreSaveStatus.CodeExists or StoreSaveStatus.StatusInvalid or StoreSaveStatus.QuantityInvalid or StoreSaveStatus.NotDeletable or StoreSaveStatus.Changed or StoreSaveStatus.UnitInvalid
                    or StoreSaveStatus.ImagesTooMany or StoreSaveStatus.Done or StoreSaveStatus.DateInvalid or StoreSaveStatus.NotReversible or StoreSaveStatus.ReasonCodeInvalid
                    or StoreSaveStatus.InsufficientStock or StoreSaveStatus.ReasonRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
