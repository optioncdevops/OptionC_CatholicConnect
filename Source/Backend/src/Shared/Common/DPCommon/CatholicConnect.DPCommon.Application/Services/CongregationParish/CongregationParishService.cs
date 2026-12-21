namespace CatholicConnect.DPCommon.Application.Services.CongregationParish
{
    /// <summary>
    /// Business-logic implementation of ICongregationParishService for the DPCommon library (the parish links of a congregation present in a diocese, RC13).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Parishes tab of both menus, refuses an Entrusted link on the Women menu before the database, maps the typed procedure outcomes
    ///   to catalog messages and explicit status codes, and logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationParishService(ICongregationParishRepository repository, UserContextData userContext, ILogger<CongregationParishService> logger): ICongregationParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab (server-side paging, search, sort, kind and status filters).
        /// Request Flow: {Men|Women}CongregationParishController.GetParishes() -> CongregationParishService.GetListAsync() -> ICongregationParishRepository.GetListAsync().
        /// Validation Details: CongregationParishQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationParishRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationParishesFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parishes of the diocese that match the search text.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Parish select of the Add Parish dialog (with the presence: parishes it already links are left out) and of the house form (without).
        /// Request Flow: {Men|Women}CongregationParishController.GetParishOptions() -> CongregationParishService.GetParishOptionsAsync() -> ICongregationParishRepository.GetParishOptionsAsync().
        /// Validation Details: CongregationParishOptionQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: At most CongregationLimits.ParishOptionsMaxRows rows, searched in SQL by prefix.
        /// Repository Interaction: Calls ICongregationParishRepository.GetParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the parishes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the search text.</param>
        /// <returns>ResultArgs containing the parishes.</returns>
        public async Task<ResultArgs> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetParishOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationParishOptionsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Links a presence to a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Parish dialog.
        /// Request Flow: {Men|Women}CongregationParishController.SaveParish() -> CongregationParishService.AddAsync() -> ICongregationParishRepository.AddAsync().
        /// Validation Details: CongregationParishDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Entrusted on the Women menu is refused here without a database call (RC13; the procedure refuses it again, -8); a new identifier is Created;
        /// a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationParishRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the parish and the link fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (IsEntrustedOnWomen(type, input.LinkKind))
                {
                    (result.StatusCode, result.StatusMessage) = MapRefusal(CongregationParishOutcome.EntrustedMenOnly);
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddAsync(type, input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationParishOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationParishFailed, input.PresenceId, type, input.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Parish dialog.
        /// Request Flow: {Men|Women}CongregationParishController.UpdateParish() -> CongregationParishService.UpdateAsync() -> ICongregationParishRepository.UpdateAsync().
        /// Validation Details: CongregationParishUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Entrusted on the Women menu is refused without a database call; 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationParishRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (IsEntrustedOnWomen(type, input.LinkKind))
                {
                    (result.StatusCode, result.StatusMessage) = MapRefusal(CongregationParishOutcome.EntrustedMenOnly);
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationParishOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationParishOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationParishFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Link dialog.
        /// Request Flow: {Men|Women}CongregationParishController.EndParish() -> CongregationParishService.EndAsync() -> ICongregationParishRepository.EndAsync().
        /// Validation Details: CongregationParishEndDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Ended; an end before the start is BadRequest ("Ended On Cannot Be Before Started On."); a link already ended is Conflict; one of another
        /// diocese or type is NotFound.
        /// Repository Interaction: Calls ICongregationParishRepository.EndAsync().
        /// Response Details: Success with "Parish Link Ended Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAsync(CongregationType type, CongregationParishEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationParishOutcome)await repository.EndAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        CongregationParishOutcome.Done => (ErrorCodes.Success, DPCommonMessages.ParishLinkEnded),
                        CongregationParishOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.EndedOnBeforeStart),
                        CongregationParishOutcome.NotFound or CongregationParishOutcome.AlreadyEnded or CongregationParishOutcome.AlreadyLinked or CongregationParishOutcome.AlreadyEntrusted
                            or CongregationParishOutcome.EntrustedMenOnly or CongregationParishOutcome.ParishInvalid => MapRefusal(outcome),
                        _ => MapRefusal(outcome)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.EndCongregationParishFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Parishes tab (a link entered by mistake).
        /// Request Flow: {Men|Women}CongregationParishController.DeleteParish() -> CongregationParishService.DeleteAsync() -> ICongregationParishRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A link of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationParishRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The link identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationParishOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationParishOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationParishFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Tells whether a link is Entrusted on the Women menu (only a men's congregation can be entrusted with a parish, RC13).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="linkKind">The link kind of the form.</param>
        /// <returns>True when the link must be refused.</returns>
        public static bool IsEntrustedOnWomen(CongregationType type, byte linkKind)
        {
            return type == CongregationType.Women && linkKind == (byte)CongregationLinkKind.Entrusted;
        }

        /// <summary>
        /// Maps a refused outcome of the parish link procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationParishOutcome outcome)
        {
            return outcome switch
            {
                CongregationParishOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationParishOutcome.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ParishNotInDiocese),
                CongregationParishOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.ParishLinkDatesInvalid),
                CongregationParishOutcome.EntrustedMenOnly => (ErrorCodes.UnprocessableEntity, DPCommonMessages.EntrustedMenOnly),
                CongregationParishOutcome.AlreadyEnded => (ErrorCodes.Conflict, DPCommonMessages.ParishLinkAlreadyEnded),
                CongregationParishOutcome.AlreadyEntrusted => (ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyEntrusted),
                CongregationParishOutcome.AlreadyLinked => (ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyLinked),
                CongregationParishOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
