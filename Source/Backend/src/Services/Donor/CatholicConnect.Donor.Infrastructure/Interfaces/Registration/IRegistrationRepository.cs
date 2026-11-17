namespace CatholicConnect.Donor.Infrastructure.Interfaces.Registration
{
    /// <summary>
    /// Repository interface of the public sign-up of the Donor app (Donor.usp_Registration_Manage).
    /// </summary>
    public interface IRegistrationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisations open for public sign-up.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the sign-up form.
        /// Request Flow: RegistrationService.GetOrganizationsAsync() -> IRegistrationRepository.GetOrganizationsAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None.
        /// Business Logic: None; the procedure returns the organisations with an active Donor licence, by name.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The organisations (a bounded option list).
        /// </remarks>
        /// <returns>The organisations.</returns>
        Task<List<OrganizationResult>> GetOrganizationsAsync();

        /// <summary>
        /// Tells whether an e-mail is new, an existing account or already a member of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail step of the sign-up form.
        /// Request Flow: RegistrationService.CheckEmailAsync() -> IRegistrationRepository.CheckEmailAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None; CheckEmailDTOValidator ran before.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 2 (DefaultNumber.Two) with @Email and @OrgId.
        /// Response Details: The status.
        /// </remarks>
        /// <param name="input">The organisation and the e-mail.</param>
        /// <returns>The status, or null when the procedure answered nothing.</returns>
        Task<EmailCheckResult?> CheckEmailAsync(CheckEmailDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a user up to an organisation with the role Donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: RegistrationService.SignUpAsync() -> IRegistrationRepository.SignUpAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None; SignUpDTOValidator ran before.
        /// Business Logic: None; the procedure creates the account or adds the membership in one transaction; the role is fixed there.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 3 (DefaultNumber.Three) with @OrgId, @Email, @FirstName, @LastName and @Password.
        /// Response Details: The outcome code (SignUpOutcome).
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome code.</returns>
        Task<int> SignUpAsync(SignUpDTO input);

        #endregion POST Methods
    }
}
