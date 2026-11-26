namespace CatholicConnect.Diocese.Application.Services.Vicariate
{
    /// <summary>
    /// Business-logic implementation of IVicariateService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the vicariate screens, maps the procedure results to messages and logs failures.
    /// </summary>
    public class VicariateService(IVicariateRepository repository, UserContextData userContext, ILogger<VicariateService> logger): IVicariateService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: The vicariate list.
        /// Request Flow: VicariateController.GetVicariates() -> VicariateService.GetVicariateListAsync() -> IVicariateRepository.GetVicariateListAsync().
        /// Validation Details: VicariateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetVicariateListAsync(VicariateQueryDTO query)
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
                    result.ResultData = await repository.GetVicariateListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetVicariatesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate edit form.
        /// Request Flow: VicariateController.GetVicariate() -> VicariateService.GetVicariateByIdAsync() -> IVicariateRepository.GetVicariateByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A vicariate of another diocese, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>ResultArgs containing the vicariate.</returns>
        public async Task<ResultArgs> GetVicariateByIdAsync(int id)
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
                    var vicariate = await repository.GetVicariateByIdAsync(id);
                    result.StatusCode = vicariate is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = vicariate is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = vicariate;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetVicariateFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the vicariate form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicar General list and tell the form whether the Id is typed.
        /// Request Flow: VicariateController.GetVicariateOptions() -> VicariateService.GetVicariateOptionsAsync() -> IVicariateRepository.GetVicariateOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An empty vicar list is a normal answer.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetVicariateOptionsAsync()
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
                    result.ResultData = await repository.GetVicariateOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetVicariateOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parishes that can be added to one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the picker of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: VicariateController.GetVicariateParishOptions() -> VicariateService.GetVicariateParishOptionsAsync() -> IVicariateRepository.GetVicariateParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An empty list is a normal answer; the repository limits the list to the user's diocese.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the parishes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>ResultArgs containing the parishes.</returns>
        public async Task<ResultArgs> GetVicariateParishOptionsAsync(int id)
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
                    result.ResultData = await repository.GetVicariateParishOptionsAsync(id);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetVicariateParishOptionsFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a vicariate to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: VicariateController.SaveVicariate() -> VicariateService.AddVicariateAsync() -> IVicariateRepository.AddVicariateAsync().
        /// Validation Details: VicariateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate code, name or e-mail is Conflict with
        /// its message; a missing code or an invalid vicar is UnprocessableEntity with its message.
        /// Repository Interaction: Calls IVicariateRepository.AddVicariateAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new vicariate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddVicariateAsync(VicariateDTO input)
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddVicariateAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (VicariateSaveStatus)saved switch
                    {
                        VicariateSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.VicariateCodeExists),
                        VicariateSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.VicariateNameExists),
                        VicariateSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.VicariateEmailExists),
                        VicariateSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateCodeRequired),
                        VicariateSaveStatus.InvalidVicar => (ErrorCodes.UnprocessableEntity, DioceseMessages.VicarInvalid),
                        VicariateSaveStatus.NotFound or VicariateSaveStatus.Done or VicariateSaveStatus.InUse or VicariateSaveStatus.InvalidParish or VicariateSaveStatus.ParishInOtherVicariate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveVicariateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: VicariateController.UpdateVicariate() -> VicariateService.UpdateVicariateAsync() -> IVicariateRepository.UpdateVicariateAsync().
        /// Validation Details: VicariateUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; duplicates are Conflict; an invalid vicar is
        /// UnprocessableEntity.
        /// Repository Interaction: Calls IVicariateRepository.UpdateVicariateAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateVicariateAsync(VicariateUpdateDTO input)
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var status = await repository.UpdateVicariateAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        VicariateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        VicariateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        VicariateSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.VicariateNameExists),
                        VicariateSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.VicariateEmailExists),
                        VicariateSaveStatus.InvalidVicar => (ErrorCodes.UnprocessableEntity, DioceseMessages.VicarInvalid),
                        VicariateSaveStatus.CodeExists or VicariateSaveStatus.CodeRequired or VicariateSaveStatus.InUse or VicariateSaveStatus.InvalidParish or VicariateSaveStatus.ParishInOtherVicariate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateVicariateFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds parishes of the diocese to a vicariate.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the picker of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: VicariateController.AddParishesToVicariate() -> VicariateService.AddParishesToVicariateAsync() -> IVicariateRepository.AddParishesToVicariateAsync().
        /// Validation Details: VicariateParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound (the vicariate is not one of the diocese) is "No Record Found."; InvalidParish is
        /// UnprocessableEntity with "A Selected Parish Is Not A Parish Of This Diocese."; ParishInOtherVicariate (the parish is in another
        /// vicariate and is not moved) is UnprocessableEntity with "A Selected Parish Already Belongs To Another Vicariate.".
        /// Repository Interaction: Calls IVicariateRepository.AddParishesToVicariateAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The vicariate and the parishes to add.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddParishesToVicariateAsync(VicariateParishDTO input)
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
                    var status = await repository.AddParishesToVicariateAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        VicariateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        VicariateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        VicariateSaveStatus.InvalidParish => (ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateParishInvalid),
                        VicariateSaveStatus.ParishInOtherVicariate => (ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateParishInOtherVicariate),
                        VicariateSaveStatus.CodeExists or VicariateSaveStatus.NameExists or VicariateSaveStatus.EmailExists or VicariateSaveStatus.CodeRequired or VicariateSaveStatus.InvalidVicar or VicariateSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.AddParishesToVicariateFailed, input.VicariateId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a vicariate of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: VicariateController.DeleteVicariate() -> VicariateService.DeleteVicariateAsync() -> IVicariateRepository.DeleteVicariateAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; a vicariate used by parishes is Conflict with
        /// "This Vicariate Is Used By Parishes And Cannot Be Deleted.".
        /// Repository Interaction: Calls IVicariateRepository.DeleteVicariateAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteVicariateAsync(int id)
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
                    var status = await repository.DeleteVicariateAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        VicariateSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        VicariateSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        VicariateSaveStatus.InUse => (ErrorCodes.Conflict, DioceseMessages.VicariateInUse),
                        VicariateSaveStatus.CodeExists or VicariateSaveStatus.NameExists or VicariateSaveStatus.EmailExists or VicariateSaveStatus.CodeRequired or VicariateSaveStatus.InvalidVicar or VicariateSaveStatus.InvalidParish or VicariateSaveStatus.ParishInOtherVicariate => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteVicariateFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
