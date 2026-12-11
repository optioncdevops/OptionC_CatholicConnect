namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the member novenas of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps every outcome of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class NovenaService(INovenaRepository repository, UserContextData userContext, ILogger<NovenaService> logger): INovenaService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the novenas with the caller's progress.
        /// </summary>
        /// <remarks>
        /// Purpose: The Novenas tab of the Prayer page.
        /// Request Flow: NovenaController.GetNovenas() -> INovenaService.GetNovenasAsync() -> INovenaRepository.GetNovenasAsync().
        /// Validation Details: NovenaQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the procedure scopes the list to the parish's novenas and the templates.
        /// Repository Interaction: Calls INovenaRepository.GetNovenasAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of NovenaResult.</returns>
        public async Task<ResultArgs> GetNovenasAsync(NovenaQueryDTO query)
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
                    result.ResultData = await repository.GetNovenasAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNovenasFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Joins a novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Join Novena button.
        /// Request Flow: NovenaController.JoinNovena() -> INovenaService.JoinAsync() -> INovenaRepository.JoinAsync().
        /// Validation Details: NovenaJoinDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a novena that is not shown to the parish or has ended answers 404 and an already joined novena answers 409.
        /// Repository Interaction: Calls INovenaRepository.JoinAsync().
        /// Response Details: Status 201 with "Saved successfully.", 404, 409, 401 or 500.
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> JoinAsync(NovenaJoinDTO input)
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
                    var outcome = (NovenaOutcome)(await repository.JoinAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        NovenaOutcome.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        NovenaOutcome.Blocked => (ErrorCodes.Conflict, ParishMessages.NovenaAlreadyJoined),
                        NovenaOutcome.NotFound or NovenaOutcome.DayNotYet or NovenaOutcome.Unchecked => (ErrorCodes.NotFound, ParishMessages.NovenaNotAvailable),
                        _ => (ErrorCodes.NotFound, ParishMessages.NovenaNotAvailable)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeNovenaFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks a day of a joined novena off, or takes the check away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The numbered day buttons of a novena.
        /// Request Flow: NovenaController.CheckNovenaDay() -> INovenaService.CheckDayAsync() -> INovenaRepository.CheckDayAsync().
        /// Validation Details: NovenaDayDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a novena the caller has not joined and a day that has not come yet answer 422, a day outside the novena answers 404.
        /// Repository Interaction: Calls INovenaRepository.CheckDayAsync().
        /// Response Details: Status 200 with "Day marked as prayed." or "Day unmarked.", 404, 422, 401 or 500.
        /// </remarks>
        /// <param name="input">The novena and the day.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CheckDayAsync(NovenaDayDTO input)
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
                    var outcome = (NovenaOutcome)(await repository.CheckDayAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        NovenaOutcome.Done => (ErrorCodes.Success, ParishMessages.NovenaDayChecked),
                        NovenaOutcome.Unchecked => (ErrorCodes.Success, ParishMessages.NovenaDayUnchecked),
                        NovenaOutcome.Blocked => (ErrorCodes.UnprocessableEntity, ParishMessages.NovenaNotJoined),
                        NovenaOutcome.DayNotYet => (ErrorCodes.UnprocessableEntity, ParishMessages.NovenaDayNotYet),
                        NovenaOutcome.NotFound => (ErrorCodes.NotFound, ParishMessages.NovenaDayNotInNovena),
                        _ => (ErrorCodes.NotFound, ParishMessages.NovenaDayNotInNovena)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeNovenaFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reminder time and the intention of a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of a joined novena.
        /// Request Flow: NovenaController.UpdateNovenaJoin() -> INovenaService.UpdateJoinAsync() -> INovenaRepository.UpdateJoinAsync().
        /// Validation Details: NovenaJoinDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a novena the caller has not joined answers 404.
        /// Repository Interaction: Calls INovenaRepository.UpdateJoinAsync().
        /// Response Details: Status 200 with "Updated successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateJoinAsync(NovenaJoinDTO input)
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
                    var outcome = (NovenaOutcome)(await repository.UpdateJoinAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome == NovenaOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.NovenaNotAvailable);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeNovenaFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Leaves a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Leave action of a joined novena.
        /// Request Flow: NovenaController.LeaveNovena() -> INovenaService.LeaveAsync() -> INovenaRepository.LeaveAsync().
        /// Validation Details: None; an identifier below 1 answers 404.
        /// Business Logic: A caller without a user is refused; a novena the caller has not joined answers 404; the checked days go with the join.
        /// Repository Interaction: Calls INovenaRepository.LeaveAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The novena identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> LeaveAsync(int id)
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
                    var outcome = id > 0 ? (NovenaOutcome)(await repository.LeaveAsync(id)).Result : NovenaOutcome.NotFound;
                    (result.StatusCode, result.StatusMessage) = outcome == NovenaOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.NovenaNotAvailable);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeNovenaFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
