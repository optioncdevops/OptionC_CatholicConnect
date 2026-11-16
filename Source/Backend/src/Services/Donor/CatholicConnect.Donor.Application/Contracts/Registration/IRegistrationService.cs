namespace CatholicConnect.Donor.Application.Contracts.Registration
{
    /// <summary>
    /// Service contract of the public sign-up of the Donor app (legacy validate-publicuser-email, donor-registration, ValidateUserViaEmail).
    /// Acts as the business-logic layer between RegistrationController and IRegistrationRepository.
    /// </summary>
    public interface IRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisations open for public sign-up.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the sign-up form.
        /// Request Flow: RegistrationController.GetOrganizations() -> IRegistrationService.GetOrganizationsAsync() -> IRegistrationRepository.GetOrganizationsAsync().
        /// Validation Details: None.
        /// Business Logic: Only organisations with an active Donor licence.
        /// Repository Interaction: Calls IRegistrationRepository.GetOrganizationsAsync().
        /// Response Details: ResultArgs with the list, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the organisations.</returns>
        Task<ResultArgs> GetOrganizationsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Tells whether an e-mail is new, an existing account or already a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail step of the sign-up form.
        /// Request Flow: RegistrationController.CheckEmail() -> IRegistrationService.CheckEmailAsync() -> IRegistrationRepository.CheckEmailAsync().
        /// Validation Details: CheckEmailDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IRegistrationRepository.CheckEmailAsync().
        /// Response Details: ResultArgs with an EmailCheckResult, or InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation and the e-mail.</param>
        /// <returns>ResultArgs with the status.</returns>
        Task<ResultArgs> CheckEmailAsync(CheckEmailDTO input);

        /// <summary>
        /// Signs a user up to an organisation with the role Donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: RegistrationController.SignUp() -> IRegistrationService.SignUpAsync() -> IRegistrationRepository.SignUpAsync().
        /// Validation Details: SignUpDTOValidator ran before the action (names, e-mail, strength rule).
        /// Business Logic: A new e-mail creates an account; an existing account must give its own password; the role is always Donor.
        /// Repository Interaction: Calls IRegistrationRepository.SignUpAsync().
        /// Response Details: ResultArgs with Created, Success, Conflict, UnprocessableEntity, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SignUpAsync(SignUpDTO input);

        #endregion POST Methods
    }
}
