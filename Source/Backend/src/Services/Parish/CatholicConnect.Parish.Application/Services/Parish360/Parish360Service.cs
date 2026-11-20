namespace CatholicConnect.Parish.Application.Services.Parish360
{
    /// <summary>
    /// Business-logic implementation of IParish360Service for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Parish 360 View and logs failures; the parish, the user and the role are the token's; names of people are answered
    ///   only for the sections the role may read (plan section 4.3), the counts for every caller; the parish logo is read under the service file root.
    /// </summary>
    public class Parish360Service(IParish360Repository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<Parish360Service> logger): IParish360Service
    {
        #region GET Methods

        /// <summary>
        /// Returns the 360 View of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish 360 View page.
        /// Request Flow: Parish360Controller.GetParish360() -> Parish360Service.GetParish360Async() -> IParish360Repository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure sends only the sections the role may read; this method applies the same access row once more before answering, so a
        /// section with names (clergy, clusters, the entries of each register, activities) leaves the API only with its right; the counts are kept for every
        /// caller. For a parishioner of role 10 (ParishRoleIds.Member) the pastor's mobile is blanked (a private number; the pastor's e-mail and the parish's own
        /// phone and e-mail, its public contact, stay; the clergy rows carry no mobile). The parish logo is attached (a missing file is logged and the page is
        /// shown without it).
        /// Repository Interaction: Calls IParish360Repository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a Parish360Result; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the 360 View.</returns>
        public async Task<ResultArgs> GetParish360Async()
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
                    var view = await repository.GetAsync();
                    if (view is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var access = view.Access;
                        view.Clergy = access.CanReadClergy ? view.Clergy : [];
                        view.Clusters = access.CanReadClusters ? view.Clusters : [];
                        view.UpcomingActivities = access.CanReadActivities ? view.UpcomingActivities : [];
                        view.RecentSacraments = [.. view.RecentSacraments.Where(entry =>
                            (entry.FeatureId == (int)ParishFeature.Baptism && access.CanReadBaptisms)
                            || (entry.FeatureId == (int)ParishFeature.Eucharist && access.CanReadEucharists)
                            || (entry.FeatureId == (int)ParishFeature.Confirmation && access.CanReadConfirmations)
                            || (entry.FeatureId == (int)ParishFeature.Matrimony && access.CanReadMatrimonies)
                            || (entry.FeatureId == (int)ParishFeature.AnointingOfTheSick && access.CanReadAnointings)
                            || (entry.FeatureId == (int)ParishFeature.Funerals && access.CanReadFunerals))];
                        if (userContext.RoleId == ParishRoleIds.Member)
                        {
                            view.Parish.PastorMobile = null;
                        }

                        if (!await fileHandler.AttachLogoAsync(view.Parish))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = view;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParish360Failed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
