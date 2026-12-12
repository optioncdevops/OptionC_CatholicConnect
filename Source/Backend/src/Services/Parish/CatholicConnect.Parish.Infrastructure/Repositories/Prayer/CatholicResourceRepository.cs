namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICatholicResourceRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.CatholicResourceManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CatholicResourceRepository(IDapperHandler dapperHandler, UserContextData userContext): ICatholicResourceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of resources on the Prayer Content tab.
        /// Request Flow: ICatholicResourceService.GetCatholicResourcesAsync() -> ICatholicResourceRepository.GetCatholicResourcesAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only rows of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.CatholicResourceManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CatholicResourceListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CatholicResourceListResult>> GetCatholicResourcesAsync(CatholicResourceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CatholicResourceManage, parameters, async grid => new PagedResult<CatholicResourceListResult>
            {
                Items = [.. await grid.ReadAsync<CatholicResourceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the resources of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ICatholicResourceService.SaveCatholicResourceAsync() -> ICatholicResourceRepository.SaveCatholicResourceAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.CatholicResourceManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveCatholicResourceAsync(CatholicResourceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Kind, input.Kind, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: PrayerContentLimits.ShortTitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: PrayerContentLimits.DescriptionMaxLength);
            parameters.Add(Params.CatholicResource.Url, input.Url, DbType.String, size: PrayerContentLimits.UrlMaxLength);
            parameters.Add(Params.Common.SortOrder, input.SortOrder, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.CatholicResourceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a stored file on one of the resources of the caller's parish, replacing the file it named before.
        /// </summary>
        /// <remarks>
        /// Purpose: The file upload of the Prayer Content resource form.
        /// Request Flow: ICatholicResourceService.UploadCatholicResourceFileAsync() -> ICatholicResourceRepository.SetCatholicResourceFileAsync() -> SQL Server.
        /// Validation Details: None; the upload was validated and its signature checked before this call.
        /// Business Logic: The procedure changes only a live row of the caller's parish, stamps the update columns with the caller and returns the stored name it replaced.
        /// Repository Interaction: Runs StoredProcedure.CatholicResourceManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The id in Result (0 when not found) and PreviousStoredFileName (empty when none).
        /// </remarks>
        /// <param name="input">The resource, the original and the stored file name.</param>
        /// <returns>The outcome and the previous stored file name.</returns>
        public async Task<CatholicResourceFileResult> SetCatholicResourceFileAsync(CatholicResourceFileSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CatholicResource.OriginalFileName, input.OriginalFileName, DbType.String, size: PrayerContentLimits.ResourceFileNameMaxLength);
            parameters.Add(Params.CatholicResource.StoredFileName, input.StoredFileName, DbType.String, size: PrayerContentLimits.ResourceFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CatholicResourceFileResult>(StoredProcedure.CatholicResourceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the resources of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ICatholicResourceService.DeleteCatholicResourceAsync() -> ICatholicResourceRepository.DeleteCatholicResourceAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.CatholicResourceManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteCatholicResourceAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.CatholicResourceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the file of one of the resources of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove-file action of the Prayer Content resource form.
        /// Request Flow: ICatholicResourceService.DeleteCatholicResourceFileAsync() -> ICatholicResourceRepository.ClearCatholicResourceFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure empties both file columns of a live row of the caller's parish, stamps the update columns with the caller and returns the stored name it removed.
        /// Repository Interaction: Runs StoredProcedure.CatholicResourceManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: The id in Result (0 when not found) and PreviousStoredFileName (empty when none).
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The outcome and the previous stored file name.</returns>
        public async Task<CatholicResourceFileResult> ClearCatholicResourceFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CatholicResourceFileResult>(StoredProcedure.CatholicResourceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
