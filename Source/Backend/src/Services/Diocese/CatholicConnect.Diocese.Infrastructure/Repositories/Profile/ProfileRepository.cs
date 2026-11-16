namespace CatholicConnect.Diocese.Infrastructure.Repositories.Profile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IProfileRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Profile_Manage through IDapperHandler; the user, the diocese and the updater come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page: the account, the contact details and whether a photo is stored.
        /// Request Flow: IProfileService.GetProfileAsync() -> ProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The user is UserContextData.UserId and the diocese UserContextData.DioceseId; the contact columns are null until saved.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null when the account does not exist.
        /// </remarks>
        /// <returns>The profile, or null.</returns>
        public async Task<ProfileResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var profile = await dapperHandler.QueryFirstOrDefaultAsync<ProfileResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return profile;
        }

        /// <summary>
        /// Reads the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects.
        /// Request Flow: IProfileService.GetOptionsAsync() -> ProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two bounded lookup lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync (countries, then states).
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<ProfileOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ProfileManage, parameters, async grid => new ProfileOptionsResult
            {
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo file name and the primary role of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the photo to serve, and the folder it lives in (the role decides it), before storing a new one.
        /// Request Flow: IProfileService.GetPhotoAsync() / UploadPhotoAsync() -> ProfileRepository.GetPhotoFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The user is UserContextData.UserId; the file name is null when there is no photo.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Four (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name and the role, or null when the account does not exist.
        /// </remarks>
        /// <returns>The photo file and the role, or null.</returns>
        public async Task<ProfilePhotoFileResult?> GetPhotoFileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<ProfilePhotoFileResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contact Details dialog.
        /// Request Flow: IProfileService.UpdateContactAsync() -> ProfileRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure checks the countries and states and writes the contact columns of Diocese.Person only.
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
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ProfileLimits.MobileMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ProfileLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.MailingSameAsAddress, input.MailingSameAsAddress, DbType.Boolean);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: ProfileLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfileSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored file name of the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload.
        /// Request Flow: IProfileService.UploadPhotoAsync() -> ProfileRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the file was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure returns the file it replaced so the service can remove it.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Three (set photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result and the previous file name.
        /// </remarks>
        /// <param name="photoFileName">The server-chosen file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        public async Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.FileName, photoFileName, DbType.String, size: ProfileLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfilePhotoSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Clears the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button.
        /// Request Flow: IProfileService.RemovePhotoAsync() -> ProfileRepository.RemovePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure returns the file that was recorded so the service can remove it.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Six (remove photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result and the removed file name.
        /// </remarks>
        /// <returns>The outcome and the removed file name.</returns>
        public async Task<ProfilePhotoSaveResult> RemovePhotoAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ProfilePhotoSaveResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
