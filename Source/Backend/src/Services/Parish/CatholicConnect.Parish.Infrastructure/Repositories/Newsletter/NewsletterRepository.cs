namespace CatholicConnect.Parish.Infrastructure.Repositories.Newsletter
{
    /// <summary>
    /// Dapper (SQL Server) implementation of INewsletterRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Newsletter_Manage through IDapperHandler for the parish of UserContextData; the file names and the content type come from the
    ///   service, which stored the file; only Result DTOs leave this layer.
    /// </summary>
    public class NewsletterRepository(IDapperHandler dapperHandler, UserContextData userContext): INewsletterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the newsletters of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Newsletters grid.
        /// Request Flow: INewsletterService.GetNewslettersAsync() -> INewsletterRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: All the live newsletters of the parish without a range, else those whose first or last day falls inside it; passes the paging,
        /// search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of NewsletterResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<NewsletterResult>> GetListAsync(NewsletterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Newsletter.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Newsletter.ToDate, query.ToDate, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsletterManage, parameters, async grid => new PagedResult<NewsletterResult>
            {
                Items = [.. await grid.ReadAsync<NewsletterResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one newsletter of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: INewsletterService.GetNewsletterAsync() -> INewsletterRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A newsletter of another parish, or a deleted one, has no row.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The newsletter, or null.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The newsletter, or null.</returns>
        public async Task<NewsletterResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var newsletter = await dapperHandler.QueryFirstOrDefaultAsync<NewsletterResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
            return newsletter;
        }

        /// <summary>
        /// Reads the file names and the content type of one newsletter of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the file of a newsletter; the browser never receives the stored name or a path.
        /// Request Flow: INewsletterService.GetNewsletterFileAsync() -> INewsletterRepository.GetFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A newsletter of another parish, or a deleted one, has no row.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Six (file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names and the content type, or null.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The file, or null.</returns>
        public async Task<NewsletterFileResult?> GetFileAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<NewsletterFileResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter with its stored file to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog, after the service stored the file.
        /// Request Flow: INewsletterService.AddNewsletterAsync() -> INewsletterRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the parish and the name rule under a lock.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a NewsletterSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="file">The stored file.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> AddAsync(NewsletterDTO input, NewsletterFileDTO file)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(file);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: NewsletterLimits.NameMaxLength);
            parameters.Add(Params.Newsletter.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Newsletter.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.Newsletter.OriginalFileName, file.OriginalFileName, DbType.String, size: NewsletterLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.Newsletter.StoredFileName, file.StoredFileName, DbType.String, size: NewsletterLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Newsletter.ContentType, file.ContentType, DbType.String, size: NewsletterLimits.ContentTypeMaxLength);
            parameters.Add(Params.Newsletter.SizeBytes, file.SizeBytes, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter of the signed-in user's parish, and replaces its file when a new one was stored.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog.
        /// Request Flow: INewsletterService.UpdateNewsletterAsync() -> INewsletterRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; without a new file the file parameters are not sent, so the
        /// procedure keeps the current file; with one, the procedure answers the replaced file name for the service to delete.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a NewsletterSaveStatus and the replaced file name (null when the file is kept).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="file">The new stored file, or null to keep the current one.</param>
        /// <returns>The outcome and the replaced file.</returns>
        public async Task<NewsletterSaveResult> UpdateAsync(NewsletterUpdateDTO input, NewsletterFileDTO? file)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: NewsletterLimits.NameMaxLength);
            parameters.Add(Params.Newsletter.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Newsletter.DateTo, input.DateTo, DbType.Date);
            if (file is not null)
            {
                parameters.Add(Params.Newsletter.OriginalFileName, file.OriginalFileName, DbType.String, size: NewsletterLimits.OriginalFileNameMaxLength);
                parameters.Add(Params.Newsletter.StoredFileName, file.StoredFileName, DbType.String, size: NewsletterLimits.StoredFileNameMaxLength);
                parameters.Add(Params.Newsletter.ContentType, file.ContentType, DbType.String, size: NewsletterLimits.ContentTypeMaxLength);
                parameters.Add(Params.Newsletter.SizeBytes, file.SizeBytes, DbType.Int32);
            }

            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a newsletter of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: INewsletterService.DeleteNewsletterAsync() -> INewsletterRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the file is kept with the soft-deleted row (decision P57).
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a NewsletterSaveStatus.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
