namespace CatholicConnect.Parish.Application.Services.StoreUnit
{
    /// <summary>
    /// Business rules of the Virtual Store units: the repository answers a code (a new id, 1 done, or a refusal) and this service turns it into a status and a message from the catalog.
    /// </summary>
    public class StoreUnitService(IStoreUnitRepository repository, UserContextData userContext, ILogger<StoreUnitService> logger): IStoreUnitService
    {
        #region GET Methods

        /// <summary>Returns one page of the units visible to the parish; 401 without a signed-in user.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A result holding a PagedResult of StoreUnitResult.</returns>
        public async Task<ResultArgs> GetStoreUnitsAsync(StoreUnitQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreUnitsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>Returns one unit; 404 when it is not visible to the parish, 401 without a signed-in user.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>A result holding the unit.</returns>
        public async Task<ResultArgs> GetStoreUnitAsync(int id)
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
                    var unit = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = unit;
                    (result.StatusCode, result.StatusMessage) = unit is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreUnitsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a unit: 201 with the new id, 409 when the name exists, 404 when the parish is gone.</summary>
        /// <param name="input">The form.</param>
        /// <returns>A result holding the new id.</returns>
        public async Task<ResultArgs> AddStoreUnitAsync(StoreUnitDTO input)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreUnitFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a unit: 200 (Updated, or Activated / Deactivated when the status changed), 404 not found, 409 name exists, in use or a system unit.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>A result with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreUnitAsync(StoreUnitUpdateDTO input)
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
                    string doneMessage = before is null || before.IsActive == input.IsActive ? ErrorMessages.UpdatedSuccessfully : input.IsActive ? ParishMessages.StoreMasterActivated : ParishMessages.StoreMasterDeactivated;
                    (result.StatusCode, result.StatusMessage) = saved.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, doneMessage) : MapRefusal((StoreSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreUnitFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a unit: 200, 404 not found, 409 items use it or it is a system unit.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>A result with the outcome.</returns>
        public async Task<ResultArgs> DeleteStoreUnitAsync(int id)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteStoreUnitFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>Turns a refusal code of Parish.usp_StoreUnit_Manage into a status and a message of the catalog.</summary>
        /// <param name="status">The refusal code.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(StoreSaveStatus status)
        {
            return status switch
            {
                StoreSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                StoreSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.StoreUnitNameExists),
                StoreSaveStatus.UnitInUse => (ErrorCodes.Conflict, ParishMessages.StoreUnitInUse),
                StoreSaveStatus.SystemUnit => (ErrorCodes.Conflict, ParishMessages.StoreUnitIsSystem),
                StoreSaveStatus.CodeExists or StoreSaveStatus.StatusInvalid or StoreSaveStatus.QuantityInvalid or StoreSaveStatus.NotDeletable or StoreSaveStatus.Changed or StoreSaveStatus.UnitInvalid
                    or StoreSaveStatus.ImagesTooMany or StoreSaveStatus.Done or StoreSaveStatus.DateInvalid or StoreSaveStatus.NotReversible or StoreSaveStatus.ReasonCodeInvalid
                    or StoreSaveStatus.InsufficientStock or StoreSaveStatus.ReasonRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
