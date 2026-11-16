namespace CatholicConnect.Event.Infrastructure.Interfaces.Participant
{
    /// <summary>
    /// Repository interface for the participant accounts of the public portal in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Event.usp_Participant_Manage used by ParticipantAccountService and BookingService; the participant of a signed-in call is the one of the
    ///   participant token (UserContextData.UserId), never a value of the request; no password leaves the database.
    /// </summary>
    public interface IParticipantRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the account of an e-mail address and whether a typed password matches it.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant sign-in.
        /// Request Flow: IParticipantAccountService.SignInAsync() -> IParticipantRepository.GetSignInAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared by the procedure (dbo.fn_PasswordMatches); only the flag comes back.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Two (sign-in read) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The sign-in row, or null for an unknown e-mail.
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The sign-in row, or null.</returns>
        Task<ParticipantSignInRow?> GetSignInAsync(SignInDTO input);

        /// <summary>
        /// Reads the profile of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The header of the portal, the checkout pre-fill and the verified check of a booking.
        /// Request Flow: IParticipantAccountService.GetProfileAsync() / IBookingService.SaveBookingAsync() -> IParticipantRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is UserContextData.UserId; an inactive account has no row.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Three (profile) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <returns>The profile, or null.</returns>
        Task<ParticipantProfileResult?> GetProfileAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a participant account.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant sign-up.
        /// Request Flow: IParticipantAccountService.SignUpAsync() -> IParticipantRepository.AddParticipantAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure encrypts the password (dbo.usp_Password_Encrypt) and answers -1 for an e-mail already used.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.One (sign up) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new participant identifier, or -1.
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> AddParticipantAsync(ParticipantSignUpDTO input);

        /// <summary>
        /// Changes the password of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant Change Password page.
        /// Request Flow: IParticipantAccountService.ChangePasswordAsync() -> IParticipantRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the current password and encrypts the new one.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Four (change password) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -3.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Stores a new e-mail verification code of the signed-in participant (replacing the previous one).
        /// </summary>
        /// <remarks>
        /// Purpose: Send Verification Code.
        /// Request Flow: IParticipantAccountService.SendVerificationCodeAsync() -> IParticipantRepository.SaveCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure stores only a SHA-256 hash of the code with an expiry of ParticipantLimits.CodeMinutes.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Five (save a code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="code">The six-digit code.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> SaveCodeAsync(string code);

        /// <summary>
        /// Checks an e-mail verification code of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Verify E-mail.
        /// Request Flow: IParticipantAccountService.VerifyEmailAsync() -> IParticipantRepository.VerifyCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure compares the hash, counts the wrong tries (ParticipantLimits.CodeMaxAttempts) and marks the e-mail verified.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Six (verify a code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0, -4, -5 or -7.
        /// </remarks>
        /// <param name="code">The code as typed.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> VerifyCodeAsync(string code);

        #endregion POST Methods
    }
}
