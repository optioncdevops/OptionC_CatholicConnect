namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of the MattMoney account flows of the Donor microservice (POST PaymentAccount/StartSetup, Return, RegisterOrganization).
    /// Responsibility:
    /// - Declares the account set-up page of the signed-in donor, the verified hosted-page return, and the SuperAdmin registration of an
    ///   organisation; wraps every outcome in ResultArgs.
    /// </summary>
    public interface IPaymentAccountService
    {
        #region POST Methods

        /// <summary>
        /// Opens the hosted page to add or change the signed-in donor's saved account.
        /// </summary>
        /// <remarks>
        /// Purpose: Account set-up (legacy add-mmaccount-info and the "Please click here." link of My Wishlist).
        /// Request Flow: PaymentAccountController.StartSetup() -> IPaymentAccountService.StartSetupAsync() -> IPaymentGateway.StartAccountSetupAsync().
        /// Validation Details: PaymentAccountSetupDTOValidator ran before the action.
        /// Business Logic: The payer is UserContextData; the caller must be an accepted member of the organisation.
        /// Repository Interaction: None directly (the gateway reads the organisation's key).
        /// Response Details: Success with the page, Success "No Payment Account Set-Up Is Needed." (the stub), UnprocessableEntity, or
        /// InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs with the PaymentAccountSetupResult.</returns>
        Task<ResultArgs> StartSetupAsync(PaymentAccountSetupDTO input);

        /// <summary>
        /// Records a verified hosted-page return of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the donor app (contract 2; legacy MVC /donation and addtowishlist, anonymous and unsigned).
        /// Request Flow: PaymentAccountController.Return() -> IPaymentAccountService.ReturnAsync() -> IPaymentGateway.VerifyReturn(),
        /// IPaymentRepository.RecordReturnAsync().
        /// Validation Details: PaymentReturnDTOValidator ran before the action.
        /// Business Logic: Only a signed return not older than 300 s is used; the status is final only through the signed callback.
        /// Repository Interaction: Calls IPaymentRepository.RecordReturnAsync().
        /// Response Details: Success, NotFound, UnprocessableEntity, or InternalServerError.
        /// </remarks>
        /// <param name="input">The return as read from the address.</param>
        /// <returns>ResultArgs with the PaymentReturnResult.</returns>
        Task<ResultArgs> ReturnAsync(PaymentReturnDTO input);

        /// <summary>
        /// Registers an organisation with MattMoney and stores its key encrypted (SuperAdmin).
        /// </summary>
        /// <remarks>
        /// Purpose: Contract 6 (legacy MMUpdateOrgDetails at the SuperAdmin organisation save).
        /// Request Flow: PaymentAccountController.RegisterOrganization() -> IPaymentAccountService.RegisterOrganizationAsync() ->
        /// IPaymentProviderRepository, IPaymentGateway.RegisterOrganizationAsync().
        /// Validation Details: PaymentOrganizationRegisterDTOValidator ran before the action; the role is checked by DonorRoleAccessFilter.
        /// Business Logic: An organisation is registered once; the key never leaves the server.
        /// Repository Interaction: Calls IPaymentProviderRepository.GetRegistrationAsync() and SaveRegistrationAsync().
        /// Response Details: Created, NotFound, Conflict, UnprocessableEntity, or InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs with the PaymentRegistrationSavedResult.</returns>
        Task<ResultArgs> RegisterOrganizationAsync(PaymentOrganizationRegisterDTO input);

        #endregion POST Methods
    }
}
