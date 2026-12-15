namespace CatholicConnect.Parish.Infrastructure.Repositories.Profile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Profile_Manage through IDapperHandler for the signed-in user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Profile page.
        /// Request Flow: IProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user without a profile row answers the account with empty contact details; a deleted user answers null.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        public async Task<ProfileResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var profile = await dapperHandler.QueryFirstOrDefaultAsync<ProfileResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return profile;
        }

        /// <summary>
        /// Reads the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects.
        /// Request Flow: IProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries with HasStates and every active state with its country; bounded lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<ProfileOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ProfileManage, parameters, async grid => new ProfileOptionsResult
            {
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo file name of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo.
        /// Request Flow: IProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user without a photo gives null.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Four (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetPhotoFileNameAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new e-mail change code of the signed-in user for the new e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send OTP button of the Change Email dialog.
        /// Request Flow: IProfileService.SendEmailChangeCodeAsync() -> IProfileRepository.SaveEmailChangeCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user; the procedure keeps only a hash of user, e-mail and code, refuses an e-mail another account uses
        /// and a resend within ProfileLimits.EmailCodeResendSeconds, and keeps the wrong-try counter of the open hour.
        /// Repository Interaction: Runs StoredProcedure.ProfileEmailChangeManage with ActionId DefaultNumber.One (send code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileEmailStatus.
        /// </remarks>
        /// <param name="input">The new e-mail.</param>
        /// <param name="code">The code the service mails.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ProfileSaveResult> SaveEmailChangeCodeAsync(SendEmailChangeCodeDTO input, string code)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Code, code, DbType.String, size: ProfileLimits.EmailCodeLength);
            parameters.Add(Params.Profile.CodeMinutes, ProfileLimits.EmailCodeMinutes, DbType.Int32);
            parameters.Add(Params.Profile.ResendSeconds, ProfileLimits.EmailCodeResendSeconds, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfileSaveResult>(StoredProcedure.ProfileEmailChangeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Contact Details dialog.
        /// Request Flow: IProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the procedure checks the countries and states and copies the mailing address when the physical one is the same.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Two (save contact) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileSaveStatus.
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ProfileSaveResult> UpdateContactAsync(ContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ProfileLimits.PhoneMaxLength);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: ProfileLimits.ZipMaxLength);
            parameters.Add(Params.Profile.IsPhysicalSameAsMailing, input.IsPhysicalSameAsMailing, DbType.Boolean);
            parameters.Add(Params.Profile.PhysicalAddressLine1, input.PhysicalAddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Profile.PhysicalAddressLine2, input.PhysicalAddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Profile.PhysicalCity, input.PhysicalCity, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Profile.PhysicalStateId, input.PhysicalStateId, DbType.Int32);
            parameters.Add(Params.Profile.PhysicalCountryId, input.PhysicalCountryId, DbType.Int32);
            parameters.Add(Params.Profile.PhysicalZipCode, input.PhysicalZipCode, DbType.String, size: ProfileLimits.ZipMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfileSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Changes the sign-in e-mail of the signed-in user when the code mailed to it is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Email dialog.
        /// Request Flow: IProfileService.ChangeEmailAsync() -> IProfileRepository.ChangeEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the procedure checks the code for this e-mail (expiry, tries) and that no other
        /// account took the e-mail meanwhile, then removes the code.
        /// Repository Interaction: Runs StoredProcedure.ProfileEmailChangeManage with ActionId DefaultNumber.Two (verify and change) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileEmailStatus.
        /// </remarks>
        /// <param name="input">The new e-mail and the code.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<ProfileSaveResult> ChangeEmailAsync(ChangeEmailDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ProfileLimits.EmailCodeLength);
            parameters.Add(Params.Profile.MaxAttempts, ProfileLimits.EmailCodeMaxAttempts, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfileSaveResult>(StoredProcedure.ProfileEmailChangeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves only the mobile number of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Number dialog.
        /// Request Flow: IProfileService.UpdateMobileAsync() -> IProfileRepository.UpdateMobileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the addresses are not touched.
        /// Repository Interaction: Runs StoredProcedure.ProfileUpdateMobile through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileSaveStatus (Done or NotFound).
        /// </remarks>
        /// <param name="input">The mobile number.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ProfileSaveResult> UpdateMobileAsync(MobileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ProfileLimits.PhoneMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfileSaveResult>(StoredProcedure.ProfileUpdateMobile, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a photo the service has stored for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: IProfileService.UploadPhotoAsync() -> IProfileRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId; the procedure keeps the new name and answers the previous one for the file cleanup.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Three (set photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous file name.
        /// </remarks>
        /// <param name="photoFileName">The name the service stored the photo under.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: ProfileLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfilePhotoSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove photo action of My Profile.
        /// Request Flow: IProfileService.RemovePhotoAsync() -> IProfileRepository.RemovePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId; the procedure clears the name and answers it for the file cleanup, or 0 when there is none.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Six (remove photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the removed file name.
        /// </remarks>
        /// <returns>The outcome of the removal.</returns>
        public async Task<ProfilePhotoSaveResult> RemovePhotoAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfilePhotoSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
