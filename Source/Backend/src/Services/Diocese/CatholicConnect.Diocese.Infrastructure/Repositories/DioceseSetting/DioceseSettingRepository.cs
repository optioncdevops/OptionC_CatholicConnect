namespace CatholicConnect.Diocese.Infrastructure.Repositories.DioceseSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDioceseSettingRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_DioceseSetting_Manage through IDapperHandler; the diocese and the creator and updater columns come from UserContextData; only Result
    ///   DTOs leave this layer.
    /// </summary>
    public class DioceseSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IDioceseSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the settings and the banners of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: IDioceseSettingService.GetSettingAsync() -> IDioceseSettingRepository.GetSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A diocese without a settings row answers typed ids and no prefix; a deleted diocese answers null.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The settings with the banners, or null.
        /// </remarks>
        /// <returns>The settings and banners, or null.</returns>
        public async Task<DioceseSettingDetailResult?> GetSettingAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.DioceseSettingManage, parameters, async grid =>
            {
                var setting = await grid.ReadFirstOrDefaultAsync<DioceseSettingResult>();
                var banners = await grid.ReadAsync<BannerImageResult>();
                return setting is null ? null : new DioceseSettingDetailResult { Setting = setting, Banners = [.. banners] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the file names of one banner of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the banner image.
        /// Request Flow: IDioceseSettingService.GetBannerAsync() -> IDioceseSettingRepository.GetBannerFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A banner of another diocese answers null.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Five (banner file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored and original file names, or null.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<BannerFileResult?> GetBannerFileAsync(int bannerId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.DioceseSetting.BannerId, bannerId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<BannerFileResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads the stored file names of the logo and the digital signature of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo and the signature image.
        /// Request Flow: IDioceseSettingService.GetLogoAsync() / GetSignatureAsync() -> IDioceseSettingRepository.GetImageFilesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A diocese without a settings row answers null.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Eight (logo and signature files) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The two stored file names (each may be null), or null.
        /// </remarks>
        /// <returns>The stored file names, or null.</returns>
        public async Task<DioceseImageFilesResult?> GetImageFilesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var files = await dapperHandler.QueryFirstOrDefaultAsync<DioceseImageFilesResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return files;
        }

        /// <summary>
        /// Reads the time zone of the diocese of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Time Zone field of General Settings.
        /// Request Flow: IDioceseSettingService.GetTimeZoneAsync() -> DioceseSettingRepository.GetTimeZoneAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.DioceseTimeZoneManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The zone (TimeZoneId null when none is configured), or null when the diocese does not exist.
        /// </remarks>
        /// <returns>The time zone result or null.</returns>
        public async Task<DioceseTimeZoneResult?> GetTimeZoneAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var zone = await dapperHandler.QueryFirstOrDefaultAsync<DioceseTimeZoneResult>(StoredProcedure.DioceseTimeZoneManage, parameters, CommandType.StoredProcedure);
            return zone;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a banner row for a file the service has stored.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded banner.
        /// Request Flow: IDioceseSettingService.AddBannerAsync() -> IDioceseSettingRepository.AddBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy; the procedure gives the next position and refuses the eleventh banner.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Three (add banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, 0 or -3.
        /// </remarks>
        /// <param name="originalFileName">The name the file was uploaded under.</param>
        /// <param name="storedFileName">The name the service stored the file under.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<DioceseSettingSaveResult> AddBannerAsync(string originalFileName, string storedFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OriginalFileName, originalFileName, DbType.String, size: DioceseSettingLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.Common.StoredFileName, storedFileName, DbType.String, size: DioceseSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSettingSaveResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the General Settings form.
        /// Request Flow: IDioceseSettingService.SaveSettingAsync() -> IDioceseSettingRepository.SaveSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure upserts the row in one transaction.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Two (save settings) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<DioceseSettingSaveResult> SaveSettingAsync(DioceseSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.DioceseSetting.IsAutoCode, input.IsAutoCode, DbType.Boolean);
            parameters.Add(Params.DioceseSetting.VicariatePrefix, input.VicariatePrefix, DbType.String, size: DioceseSettingLimits.PrefixMaxLength);
            parameters.Add(Params.DioceseSetting.ParishPrefix, input.ParishPrefix, DbType.String, size: DioceseSettingLimits.PrefixMaxLength);
            parameters.Add(Params.DioceseSetting.MissionParishPrefix, input.MissionParishPrefix, DbType.String, size: DioceseSettingLimits.PrefixMaxLength);
            parameters.Add(Params.DioceseSetting.StaffPrefix, input.StaffPrefix, DbType.String, size: DioceseSettingLimits.PrefixMaxLength);
            parameters.Add(Params.DioceseSetting.GoogleCalendarId, input.GoogleCalendarId, DbType.String, size: DioceseSettingLimits.GoogleCalendarIdMaxLength);
            parameters.Add(Params.DioceseSetting.GoogleCalendarUrl, input.GoogleCalendarUrl, DbType.String, size: DioceseSettingLimits.GoogleCalendarUrlMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSettingSaveResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored file of the diocese logo.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the diocese logo.
        /// Request Flow: IDioceseSettingService.SaveLogoAsync() -> IDioceseSettingRepository.SaveLogoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure returns the previous file name for the cleanup.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Six (save logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or 0.
        /// </remarks>
        /// <param name="storedFileName">The name the service stored the file under.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<DioceseFileOutcomeResult> SaveLogoAsync(string storedFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.StoredFileName, storedFileName, DbType.String, size: DioceseSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseFileOutcomeResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored file of the digital signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the digital signature.
        /// Request Flow: IDioceseSettingService.SaveSignatureAsync() -> IDioceseSettingRepository.SaveSignatureAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure returns the previous file name for the cleanup.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Seven (save signature) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or 0.
        /// </remarks>
        /// <param name="storedFileName">The name the service stored the file under.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<DioceseFileOutcomeResult> SaveSignatureAsync(string storedFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.StoredFileName, storedFileName, DbType.String, size: DioceseSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseFileOutcomeResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the time zone of the diocese of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The Time Zone field of General Settings.
        /// Request Flow: IDioceseSettingService.SaveTimeZoneAsync() -> DioceseSettingRepository.SaveTimeZoneAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the zone.
        /// Business Logic: Passes the diocese and the user of the token.
        /// Repository Interaction: Runs StoredProcedure.DioceseTimeZoneManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 saved, 0 diocese not found, 2 zone not supported.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>The outcome.</returns>
        public async Task<DioceseSettingSaveResult> SaveTimeZoneAsync(DioceseTimeZoneDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.DioceseSetting.TimeZoneId, input.TimeZoneId, DbType.String, size: UsaTimeZones.IdMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSettingSaveResult>(StoredProcedure.DioceseTimeZoneManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner row of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner.
        /// Request Flow: IDioceseSettingService.DeleteBannerAsync() -> IDioceseSettingRepository.DeleteBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId; the procedure deletes only a banner of that diocese and returns its stored file name for the cleanup.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Four (delete banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the stored file name, or 0.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<DioceseFileOutcomeResult> DeleteBannerAsync(int bannerId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.DioceseSetting.BannerId, bannerId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseFileOutcomeResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the logo of the signed-in user's diocese (dbo.Diocese.LogoFileName).
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the logo card.
        /// Request Flow: IDioceseSettingService.DeleteLogoAsync() -> DioceseSettingRepository.DeleteLogoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy and no file name, so the save-logo action clears the column and returns the
        /// previous file name for the cleanup.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Six (save logo) and a null StoredFileName through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name (null when there was none), or 0 when the diocese does not exist.
        /// </remarks>
        /// <returns>The outcome of the delete.</returns>
        public async Task<DioceseFileOutcomeResult> DeleteLogoAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.StoredFileName, null, DbType.String, size: DioceseSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseFileOutcomeResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the digital signature of the signed-in user's diocese (Diocese.DioceseSetting.SignatureFileName).
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the digital signature card.
        /// Request Flow: IDioceseSettingService.DeleteSignatureAsync() -> DioceseSettingRepository.DeleteSignatureAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy and no file name, so the save-signature action clears the column and returns
        /// the previous file name for the cleanup.
        /// Repository Interaction: Runs StoredProcedure.DioceseSettingManage with ActionId DefaultNumber.Seven (save signature) and a null StoredFileName through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name (null when there was none), or 0 when the diocese does not exist.
        /// </remarks>
        /// <returns>The outcome of the delete.</returns>
        public async Task<DioceseFileOutcomeResult> DeleteSignatureAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.StoredFileName, null, DbType.String, size: DioceseSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseFileOutcomeResult>(StoredProcedure.DioceseSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
