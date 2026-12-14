namespace CatholicConnect.Parish.Infrastructure.Repositories.ParishSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishSettingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ParishSetting_Manage through IDapperHandler; the parish and the creator and updater columns come from UserContextData; only Result
    ///   DTOs leave this layer.
    /// </summary>
    public class ParishSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the settings and the banners of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: IParishSettingService.GetSettingAsync() -> IParishSettingRepository.GetSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a settings row answers automatic codes and no prefix; a deleted parish answers null.
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The settings with the banners, or null.
        /// </remarks>
        /// <returns>The settings and banners, or null.</returns>
        public async Task<ParishSettingDetailResult?> GetSettingAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishSettingManage, parameters, async grid =>
            {
                var setting = await grid.ReadFirstOrDefaultAsync<ParishSettingResult>();
                var banners = await grid.ReadAsync<BannerImageResult>();
                return setting is null ? null : new ParishSettingDetailResult { Setting = setting, Banners = [.. banners] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the file names of one banner of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the banner image.
        /// Request Flow: IParishSettingService.GetBannerAsync() -> IParishSettingRepository.GetBannerFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A banner of another parish answers null.
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.Five (banner file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored and original file names, or null.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<BannerFileResult?> GetBannerFileAsync(int bannerId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishSetting.BannerId, bannerId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<BannerFileResult>(StoredProcedure.ParishSettingManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a banner row for a file the service has stored.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded banner.
        /// Request Flow: IParishSettingService.AddBannerAsync() -> IParishSettingRepository.AddBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure gives the next position and refuses the eleventh banner.
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.Three (add banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, 0 or -3.
        /// </remarks>
        /// <param name="originalFileName">The name the file was uploaded under.</param>
        /// <param name="storedFileName">The name the service stored the file under.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<ParishSettingSaveResult> AddBannerAsync(string originalFileName, string storedFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishSetting.OriginalFileName, originalFileName, DbType.String, size: ParishSettingLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.ParishSetting.StoredFileName, storedFileName, DbType.String, size: ParishSettingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishSettingSaveResult>(StoredProcedure.ParishSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the General Settings form.
        /// Request Flow: IParishSettingService.SaveSettingAsync() -> IParishSettingRepository.SaveSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure upserts the row (a blank prefix is stored as NULL) and keeps the registration switch, which New Registrations saves (script 867).
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ParishSettingSaveResult> SaveSettingAsync(ParishSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishSetting.IsAutomaticCode, input.IsAutomaticCode, DbType.Boolean);
            parameters.Add(Params.ParishSetting.FamilyCodePrefix, input.FamilyCodePrefix, DbType.String, size: ParishSettingLimits.ProfilePrefixMaxLength);
            parameters.Add(Params.ParishSetting.MemberCodePrefix, input.MemberCodePrefix, DbType.String, size: ParishSettingLimits.ProfilePrefixMaxLength);
            parameters.Add(Params.ParishSetting.StaffCodePrefix, input.StaffCodePrefix, DbType.String, size: ParishSettingLimits.ProfilePrefixMaxLength);
            parameters.Add(Params.ParishSetting.BaptismCodePrefix, input.BaptismCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.EucharistCodePrefix, input.EucharistCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.ConfirmationCodePrefix, input.ConfirmationCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.MatrimonyCodePrefix, input.MatrimonyCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.AnointingCodePrefix, input.AnointingCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.BereavementCodePrefix, input.BereavementCodePrefix, DbType.String, size: ParishSettingLimits.RegisterPrefixMaxLength);
            parameters.Add(Params.ParishSetting.AllowFamilyHeadUpdate, input.AllowFamilyHeadUpdate, DbType.Boolean);
            parameters.Add(Params.ParishSetting.AllowMemberContactUpdate, input.AllowMemberContactUpdate, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishSettingSaveResult>(StoredProcedure.ParishSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner row of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner.
        /// Request Flow: IParishSettingService.DeleteBannerAsync() -> IParishSettingRepository.DeleteBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId; the procedure deletes only a banner of that parish and returns its stored file name for the file cleanup.
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.Four (delete banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the stored file name, or 0.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<BannerDeleteResult> DeleteBannerAsync(int bannerId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.ParishSetting.BannerId, bannerId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<BannerDeleteResult>(StoredProcedure.ParishSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
