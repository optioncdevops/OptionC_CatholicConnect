namespace CatholicConnect.ParishAcutis.Application.Services.LoginTransfer
{
    /// <summary>
    /// Business-logic implementation of ILoginTransferService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Asks the database for a one-time transfer for the administrator, or one chosen user, of a diocese or a parish, adds the address of the portal's auto-login page from the typed
    ///   LoginTransferSetting, writes the audit line, and owns every ResultArgs. The creator is the signed-in user of UserContextData, never a value of the request.
    /// </summary>
    public class LoginTransferService(ILoginTransferRepository repository, IOptions<LoginTransferSetting> options, UserContextData userContext, ILogger<LoginTransferService> logger): ILoginTransferService
    {
        #region POST Methods

        /// <summary>
        /// Creates a one-time transfer for the administrator of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the diocese and parish grids.
        /// Request Flow: DioceseController.CreateLoginTransfer() or ParishController.CreateLoginTransfer() -> LoginTransferService.CreateTransferAsync() -> ILoginTransferRepository.CreateAsync().
        /// Validation Details: The id was bound from the query string; the feature right (Read/Write on Diocese or Parish) was checked by FeatureAccessFilter before the action; the request must carry a user.
        /// Business Logic: The address of the portal must be configured (a missing value is a configuration fault: InternalServerError, logged, nothing is created). The procedure then refuses an unknown record (NotFound), a closed diocese, a missing administrator and an administrator who cannot sign in (Conflict, each with its own message); a created transfer is logged as an audit line without its id.
        /// Repository Interaction: Calls ILoginTransferRepository.CreateAsync().
        /// Response Details: Success with LoginTransferCreatedResult (transferId and portalUrl); UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateTransferAsync(LoginTransferPortal portal, int targetId)
        {
            var result = new ResultArgs();
            try
            {
                string portalUrl = portal == LoginTransferPortal.Diocese ? options.Value.DioceseUrl : options.Value.ParishUrl;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (portalUrl.Length == 0)
                {
                    AppLogger.LogError(logger, null, ParishAcutisLogMessages.LoginTransferUrlMissing, portal);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.InternalServerError;
                }
                else if (targetId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var transfer = await repository.CreateAsync(portal, targetId);
                    var status = (LoginTransferStatus)(transfer?.StatusCode ?? (int)LoginTransferStatus.NotFound);
                    if (status == LoginTransferStatus.Created && transfer?.TransferId is not null)
                    {
                        AppLogger.LogInformation(logger, null, ParishAcutisLogMessages.LoginTransferCreated, userContext.UserId, portal, targetId);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishAcutisMessages.LoginTransferCreated;
                        result.ResultData = new LoginTransferCreatedResult { TransferId = transfer.TransferId.Value.ToString("D", CultureInfo.InvariantCulture), PortalUrl = portalUrl };
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.LoginTransferRefused, userContext.UserId, portal, targetId, (int)status);
                        result.StatusCode = status is LoginTransferStatus.NotFound or LoginTransferStatus.Created ? ErrorCodes.NotFound : ErrorCodes.Conflict;
                        result.StatusMessage = status switch
                        {
                            LoginTransferStatus.NotFound or LoginTransferStatus.Created => ErrorMessages.NoRecordFound,
                            LoginTransferStatus.Closed => ParishAcutisMessages.LoginTransferDioceseClosed,
                            LoginTransferStatus.NoAdministrator => ParishAcutisMessages.LoginTransferNoAdministrator,
                            LoginTransferStatus.AdministratorBlocked or LoginTransferStatus.UserNotFound or LoginTransferStatus.UserBlocked => ParishAcutisMessages.LoginTransferAdministratorBlocked,
                            _ => ParishAcutisMessages.LoginTransferAdministratorBlocked
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CreateLoginTransferFailed, portal, targetId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Creates a one-time transfer for one chosen user of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Diocese Users and Parish Users pages.
        /// Request Flow: DioceseController.CreateUserLoginTransfer() or ParishController.CreateUserLoginTransfer() -> LoginTransferService.CreateUserTransferAsync() -> ILoginTransferRepository.CreateForUserAsync().
        /// Validation Details: The ids were bound from the query string; the feature right (Read/Write on Diocese or Parish) was checked by FeatureAccessFilter before the action; the request must carry a user; an id below 1 is BadRequest before the database is read.
        /// Business Logic: The address of the portal must be configured (a missing value is a configuration fault: InternalServerError, logged, nothing is created). The procedure then refuses an unknown diocese or parish and a user who is not one of its users (NotFound), a closed diocese and a user who cannot sign in (Conflict, each with its own message); a created transfer is logged as an audit line without its id.
        /// Repository Interaction: Calls ILoginTransferRepository.CreateForUserAsync().
        /// Response Details: Success with LoginTransferCreatedResult (transferId and portalUrl); UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <param name="userId">The id of the user to sign in as.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateUserTransferAsync(LoginTransferPortal portal, int targetId, int userId)
        {
            var result = new ResultArgs();
            try
            {
                string portalUrl = portal == LoginTransferPortal.Diocese ? options.Value.DioceseUrl : options.Value.ParishUrl;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (portalUrl.Length == 0)
                {
                    AppLogger.LogError(logger, null, ParishAcutisLogMessages.LoginTransferUrlMissing, portal);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.InternalServerError;
                }
                else if (targetId <= 0 || userId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var transfer = await repository.CreateForUserAsync(portal, targetId, userId);
                    var status = (LoginTransferStatus)(transfer?.StatusCode ?? (int)LoginTransferStatus.NotFound);
                    if (status == LoginTransferStatus.Created && transfer?.TransferId is not null)
                    {
                        AppLogger.LogInformation(logger, null, ParishAcutisLogMessages.UserLoginTransferCreated, userContext.UserId, portal, targetId, userId);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishAcutisMessages.LoginTransferCreated;
                        result.ResultData = new LoginTransferCreatedResult { TransferId = transfer.TransferId.Value.ToString("D", CultureInfo.InvariantCulture), PortalUrl = portalUrl };
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.UserLoginTransferRefused, userContext.UserId, portal, targetId, userId, (int)status);
                        bool notFound = status is LoginTransferStatus.NotFound or LoginTransferStatus.UserNotFound or LoginTransferStatus.Created;
                        result.StatusCode = notFound ? ErrorCodes.NotFound : ErrorCodes.Conflict;
                        result.StatusMessage = notFound ? ErrorMessages.NoRecordFound : status == LoginTransferStatus.Closed ? ParishAcutisMessages.LoginTransferDioceseClosed : ParishAcutisMessages.LoginTransferUserBlocked;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CreateUserLoginTransferFailed, portal, targetId, userId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
