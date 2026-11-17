namespace CatholicConnect.Donor.Application.Services.Registration
{
    /// <summary>
    /// Business-logic implementation of IRegistrationService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IRegistrationRepository, turns the sign-up outcome of the procedure into the status and the catalog message, and owns every ResultArgs.
    /// </summary>
    public class RegistrationService(IRegistrationRepository repository, ILogger<RegistrationService> logger): IRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisations open for public sign-up.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the sign-up form.
        /// Request Flow: RegistrationController.GetOrganizations() -> RegistrationService.GetOrganizationsAsync() -> IRegistrationRepository.GetOrganizationsAsync().
        /// Validation Details: None.
        /// Business Logic: Only organisations with an active Donor licence (legacy GetVMSOrVMSOrganizations with Isdms); an empty list is a success.
        /// Repository Interaction: Calls IRegistrationRepository.GetOrganizationsAsync() (Donor.usp_Registration_Manage ActionId 1).
        /// Response Details: Success with "Data Retrieved Successfully." and the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the organisations.</returns>
        public async Task<ResultArgs> GetOrganizationsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetOrganizationsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetOrganizationsFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Tells whether an e-mail is new, an existing account or already a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail step of the sign-up form (legacy validate-publicuser-email).
        /// Request Flow: RegistrationController.CheckEmail() -> RegistrationService.CheckEmailAsync() -> IRegistrationRepository.CheckEmailAsync().
        /// Validation Details: CheckEmailDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure (Donor.usp_Registration_Manage ActionId 2).
        /// Repository Interaction: Calls IRegistrationRepository.CheckEmailAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an EmailCheckResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the e-mail.</param>
        /// <returns>ResultArgs with the status.</returns>
        public async Task<ResultArgs> CheckEmailAsync(CheckEmailDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.CheckEmailAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.CheckEmailFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Signs a user up to an organisation with the role Donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form (legacy donor-registration and ValidateUserViaEmail).
        /// Request Flow: RegistrationController.SignUp() -> RegistrationService.SignUpAsync() -> IRegistrationRepository.SignUpAsync().
        /// Validation Details: SignUpDTOValidator ran before the action.
        /// Business Logic: The procedure decides in one transaction (Donor.usp_Registration_Manage ActionId 3); the role is always Donor and
        /// never comes from the client (the legacy took it from the request), and a deleted account is never reactivated. Outcomes:
        /// Created (new account) Created; Joined (existing account added) Success; AlreadyMember Conflict; WrongPassword and OrganizationClosed
        /// UnprocessableEntity; AccountUnavailable and MembershipRemoved Forbidden; any other code InternalServerError.
        /// Repository Interaction: Calls IRegistrationRepository.SignUpAsync().
        /// Response Details: The status and the catalog message of the outcome; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SignUpAsync(SignUpDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var outcome = (SignUpOutcome)await repository.SignUpAsync(input);
                switch (outcome)
                {
                    case SignUpOutcome.Created:
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = DonorMessages.SignedUpSuccessfully;
                        AppLogger.LogInformation(logger, null, DonorLogMessages.SignedUp, input.OrganizationId, outcome);
                        break;
                    case SignUpOutcome.Joined:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.JoinedSuccessfully;
                        AppLogger.LogInformation(logger, null, DonorLogMessages.SignedUp, input.OrganizationId, outcome);
                        break;
                    case SignUpOutcome.AlreadyMember:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.AlreadyMember;
                        break;
                    case SignUpOutcome.WrongPassword:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.ExistingAccountPasswordIncorrect;
                        break;
                    case SignUpOutcome.OrganizationClosed:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.OrganizationNotOpen;
                        break;
                    case SignUpOutcome.AccountUnavailable:
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = DonorMessages.AccountUnavailable;
                        break;
                    case SignUpOutcome.MembershipRemoved:
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = DonorMessages.MembershipRemoved;
                        break;
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.InternalServerError;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SignUpFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
