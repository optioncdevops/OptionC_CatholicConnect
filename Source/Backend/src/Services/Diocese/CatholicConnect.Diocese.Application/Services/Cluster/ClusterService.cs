namespace CatholicConnect.Diocese.Application.Services.Cluster
{
    /// <summary>
    /// Business-logic implementation of IClusterService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the cluster screens, maps the procedure results to messages and logs failures.
    /// </summary>
    public class ClusterService(IClusterRepository repository, UserContextData userContext, ILogger<ClusterService> logger): IClusterService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's clusters.
        /// </summary>
        /// <remarks>
        /// Purpose: The cluster list.
        /// Request Flow: ClusterController.GetClusters() -> ClusterService.GetClusterListAsync() -> IClusterRepository.
        /// Validation Details: ClusterQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the parish filter on as given.
        /// Repository Interaction: Calls IClusterRepository.GetClusterListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetClusterListAsync(ClusterQueryDTO query)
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
                    result.ResultData = await repository.GetClusterListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetClustersFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one cluster of the diocese with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: The cluster edit form.
        /// Request Flow: ClusterController.GetCluster() -> ClusterService.GetClusterByIdAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A cluster outside the diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IClusterRepository.GetClusterByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>ResultArgs containing the cluster.</returns>
        public async Task<ResultArgs> GetClusterByIdAsync(int id)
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
                    var cluster = await repository.GetClusterByIdAsync(id);
                    result.StatusCode = cluster is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = cluster is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = cluster;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetClusterFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the cluster form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes and Main Parish lists and tell the form whether the Id is typed.
        /// Request Flow: ClusterController.GetClusterOptions() -> ClusterService.GetClusterOptionsAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer.
        /// Repository Interaction: Calls IClusterRepository.GetClusterOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetClusterOptionsAsync()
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
                    result.ResultData = await repository.GetClusterOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetClusterOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a cluster to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ClusterController.SaveCluster() -> ClusterService.AddClusterAsync() -> IClusterRepository.
        /// Validation Details: ClusterDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Notes (rich text) are sanitised with ConversionHelper.ToSafeRichText (null when no text is left). A positive result is the new id (Created,
        /// "Saved Successfully."); a duplicate Id, a parish of another cluster or with a parish priest (the parish named) or a parish priest who is not free is Conflict; too few parishes, an invalid parish, a main parish that is
        /// not one of the parishes or a missing Id is UnprocessableEntity, each with its message.
        /// Repository Interaction: Calls IClusterRepository.AddClusterAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new cluster.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddClusterAsync(ClusterDTO input)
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
                    var outcome = await repository.AddClusterAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ClusterSaveStatus)outcome.Result switch
                    {
                        ClusterSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.ClusterCodeExists),
                        ClusterSaveStatus.ParishInOtherCluster => (ErrorCodes.Conflict, string.Format(CultureInfo.InvariantCulture, DioceseMessages.ClusterParishInOtherCluster, outcome.ParishName ?? DioceseMessages.ClusterParishInOtherClusterUnnamed)),
                        ClusterSaveStatus.TooFewParishes => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterTooFewParishes),
                        ClusterSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterParishInvalid),
                        ClusterSaveStatus.MainParishNotInCluster => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterMainParishNotInCluster),
                        ClusterSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired),
                        ClusterSaveStatus.ParishHasPriest => (ErrorCodes.Conflict, string.Format(CultureInfo.InvariantCulture, DioceseMessages.ClusterParishHasPriest, outcome.ParishName ?? DioceseMessages.ClusterParishInOtherClusterUnnamed)),
                        ClusterSaveStatus.PastorNotAvailable => (ErrorCodes.Conflict, DioceseMessages.ClusterPastorNotAvailable),
                        ClusterSaveStatus.HasClergy or ClusterSaveStatus.MainParishLocked or ClusterSaveStatus.NotFound or ClusterSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = outcome.Result > 0 ? outcome.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveClusterFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ClusterController.UpdateCluster() -> ClusterService.UpdateClusterAsync() -> IClusterRepository.
        /// Validation Details: ClusterUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Notes (rich text) are sanitised with ConversionHelper.ToSafeRichText. Done is "Updated Successfully."; NotFound is "No Record Found."; a parish of
        /// another cluster or with a parish priest is Conflict (the parish named), as is a parish priest who is not free; a main parish change while clergy serve the cluster is Conflict; too few parishes, an invalid parish or a main
        /// parish that is not one of the parishes is UnprocessableEntity.
        /// Repository Interaction: Calls IClusterRepository.UpdateClusterAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateClusterAsync(ClusterUpdateDTO input)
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
                    var outcome = await repository.UpdateClusterAsync(input);
                    (result.StatusCode, result.StatusMessage) = (ClusterSaveStatus)outcome.Result switch
                    {
                        ClusterSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ClusterSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ClusterSaveStatus.ParishInOtherCluster => (ErrorCodes.Conflict, string.Format(CultureInfo.InvariantCulture, DioceseMessages.ClusterParishInOtherCluster, outcome.ParishName ?? DioceseMessages.ClusterParishInOtherClusterUnnamed)),
                        ClusterSaveStatus.MainParishLocked => (ErrorCodes.Conflict, DioceseMessages.ClusterMainParishLocked),
                        ClusterSaveStatus.ParishHasPriest => (ErrorCodes.Conflict, string.Format(CultureInfo.InvariantCulture, DioceseMessages.ClusterParishHasPriest, outcome.ParishName ?? DioceseMessages.ClusterParishInOtherClusterUnnamed)),
                        ClusterSaveStatus.PastorNotAvailable => (ErrorCodes.Conflict, DioceseMessages.ClusterPastorNotAvailable),
                        ClusterSaveStatus.TooFewParishes => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterTooFewParishes),
                        ClusterSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterParishInvalid),
                        ClusterSaveStatus.MainParishNotInCluster => (ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterMainParishNotInCluster),
                        ClusterSaveStatus.CodeExists or ClusterSaveStatus.CodeRequired or ClusterSaveStatus.HasClergy => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateClusterFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a cluster of the diocese (soft delete); its parishes are free again.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ClusterController.DeleteCluster() -> ClusterService.DeleteClusterAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; a cluster served by clergy is Conflict.
        /// Repository Interaction: Calls IClusterRepository.DeleteClusterAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteClusterAsync(int id)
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
                    var status = await repository.DeleteClusterAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ClusterSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ClusterSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ClusterSaveStatus.HasClergy => (ErrorCodes.Conflict, DioceseMessages.ClusterHasClergy),
                        ClusterSaveStatus.CodeExists or ClusterSaveStatus.MainParishLocked or ClusterSaveStatus.TooFewParishes or ClusterSaveStatus.ParishInvalid or ClusterSaveStatus.MainParishNotInCluster or ClusterSaveStatus.ParishInOtherCluster or ClusterSaveStatus.CodeRequired or ClusterSaveStatus.ParishHasPriest or ClusterSaveStatus.PastorNotAvailable => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteClusterFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
