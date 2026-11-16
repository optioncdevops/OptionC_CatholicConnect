namespace CatholicConnect.Event.Infrastructure.Repositories.Participant
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParticipantRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Participant_Manage through IDapperHandler; the participant of a signed-in call is UserContextData.UserId (the participant token); passwords
    ///   go to the procedure and never come back.
    /// </summary>
    public class ParticipantRepository(IDapperHandler dapperHandler, UserContextData userContext): IParticipantRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the account of an e-mail address and whether a typed password matches it.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant sign-in.
        /// Request Flow: IParticipantAccountService.SignInAsync() -> ParticipantRepository.GetSignInAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared by the procedure; only the flag comes back.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Two (sign-in read) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The sign-in row, or null for an unknown e-mail.
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The sign-in row, or null.</returns>
        public async Task<ParticipantSignInRow?> GetSignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<ParticipantSignInRow>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the profile of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The header of the portal, the checkout pre-fill and the verified check of a booking.
        /// Request Flow: IParticipantAccountService.GetProfileAsync() / IBookingService.SaveBookingAsync() -> ParticipantRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is UserContextData.UserId; an inactive account has no row.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Three (profile) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <returns>The profile, or null.</returns>
        public async Task<ParticipantProfileResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<ParticipantProfileResult>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a participant account.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant sign-up.
        /// Request Flow: IParticipantAccountService.SignUpAsync() -> ParticipantRepository.AddParticipantAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The date of birth (validated yyyy-MM-dd) is passed as a date; the procedure trims the texts and encrypts the password.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.One (sign up) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new participant identifier, or -1.
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> AddParticipantAsync(ParticipantSignUpDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: ParticipantLimits.NameMaxLength);
            parameters.Add(Params.ParticipantAccount.MiddleName, input.MiddleName, DbType.String, size: ParticipantLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: ParticipantLimits.NameMaxLength);
            parameters.Add(Params.ParticipantAccount.DateOfBirth, ConversionHelper.ToDateOnlyNull(input.DateOfBirth, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.ParticipantAccount.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: ParticipantLimits.PhoneMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParticipantLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParticipantLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParticipantLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParticipantLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Changes the password of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant Change Password page.
        /// Request Flow: IParticipantAccountService.ChangePasswordAsync() -> ParticipantRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The participant is UserContextData.UserId; the procedure checks the current password and encrypts the new one.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Four (change password) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 or -3.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Password, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stores a new e-mail verification code of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Verification Code.
        /// Request Flow: IParticipantAccountService.SendVerificationCodeAsync() -> ParticipantRepository.SaveCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure stores only a SHA-256 hash of the code, valid ParticipantLimits.CodeMinutes.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Five (save a code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="code">The six-digit code.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> SaveCodeAsync(string code)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Code, code, DbType.String, size: ParticipantLimits.CodeLength);
            parameters.Add(Params.ParticipantAccount.CodeMinutes, ParticipantLimits.CodeMinutes, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Checks an e-mail verification code of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Verify E-mail.
        /// Request Flow: IParticipantAccountService.VerifyEmailAsync() -> ParticipantRepository.VerifyCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure compares the hash, counts the wrong tries (at most ParticipantLimits.CodeMaxAttempts) and marks the e-mail verified.
        /// Repository Interaction: Runs StoredProcedure.ParticipantManage with ActionId DefaultNumber.Six (verify a code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0, -4, -5 or -7.
        /// </remarks>
        /// <param name="code">The code as typed.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> VerifyCodeAsync(string code)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Code, code, DbType.String, size: ParticipantLimits.CodeLength);
            parameters.Add(Params.ParticipantAccount.MaxAttempts, ParticipantLimits.CodeMaxAttempts, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.ParticipantManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
