namespace CatholicConnect.Parish.Infrastructure.Repositories.ConnectCard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IConnectCardRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ConnectCard_Manage through IDapperHandler with the parish, the user and the role of UserContextData on every action (the procedure
    ///   decides what the caller may see and change); the roles travel as Parish.ConnectCardAudienceType, empty for the actions that do not use them; the file
    ///   names come from the service, which stored the files; only Result DTOs leave this layer.
    /// </summary>
    public class ConnectCardRepository(IDapperHandler dapperHandler, UserContextData userContext): IConnectCardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one card the caller may see with its audience and gallery images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view of a card.
        /// Request Flow: IConnectCardService.GetConnectCardAsync() -> IConnectCardRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A card the caller may not see (another parish's, a deleted one, or one not addressed to the caller's role today) has no result set.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync
        /// (the card, its audience, its gallery images).
        /// Response Details: The card with its audience and images, or null.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The card, or null.</returns>
        public async Task<ConnectCardResult?> GetByIdAsync(int id)
        {
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Four, roles);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var card = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConnectCardManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<ConnectCardResult>();
                row?.Audiences = [.. await grid.ReadAsync<LookupResult>()];
                row?.Images = [.. await grid.ReadAsync<ConnectCardImageResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return card;
        }

        /// <summary>
        /// Reads one page of the cards the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Connect Cards grid.
        /// Request Flow: IConnectCardService.GetConnectCardsAsync() -> IConnectCardRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The Admin and the Pastor see every live card of the parish, the author his own, the others the cards addressed to their role inside
        /// DateFrom..DateTo; filtered by the type when one is given; the search (the name contains it), the paging and the sort are passed as given; the page
        /// and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ConnectCardListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional card type.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ConnectCardListResult>> GetListAsync(ConnectCardQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Five, roles);
            parameters.Add(Params.ConnectCard.TypeId, query.TypeId, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConnectCardManage, parameters, async grid => new PagedResult<ConnectCardListResult>
            {
                Items = [.. await grid.ReadAsync<ConnectCardListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the card types and the roles a parish card may be shown to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Card Type and Show To selects of the form and the type filter of the grid.
        /// Request Flow: IConnectCardService.GetOptionsAsync() -> IConnectCardRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The four card types, and the roles of the parish other than the Admin and the pastors (two short lists, unpaged).
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The card types and the roles.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<ConnectCardOptionsResult> GetOptionsAsync()
        {
            using var roles = ToRoleTable([]);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConnectCardManage, Scope(DefaultNumber.Six, roles), async grid => new ConnectCardOptionsResult
            {
                Types = [.. await grid.ReadAsync<LookupResult>()],
                Roles = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the file names of one gallery image of a card the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a gallery image; the browser never receives the stored name or a path.
        /// Request Flow: IConnectCardService.GetImageAsync() -> IConnectCardRepository.GetImageFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An image of another card, or of a card the caller may not see, is not found (no row, or no result set when the card is not visible).
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Nine (image file) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<ConnectCardFileResult?> GetImageFileAsync(int cardId, int imageId)
        {
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Nine, roles);
            parameters.Add(Params.Common.Id, cardId, DbType.Int32);
            parameters.Add(Params.ConnectCard.ImageId, imageId, DbType.Int32);
            var file = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConnectCardManage, parameters, async grid => grid.IsConsumed ? null : await grid.ReadFirstOrDefaultAsync<ConnectCardFileResult>(), CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads the file names of the background of a card the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the background of a card; the browser never receives the stored name or a path.
        /// Request Flow: IConnectCardService.GetBackgroundAsync() -> IConnectCardRepository.GetBackgroundFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A card without a background, or one the caller may not see, is not found (no row, or no result set when the card is not visible).
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Ten (background file) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<ConnectCardFileResult?> GetBackgroundFileAsync(int id)
        {
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Ten, roles);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var file = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConnectCardManage, parameters, async grid => grid.IsConsumed ? null : await grid.ReadFirstOrDefaultAsync<ConnectCardFileResult>(), CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a card written by the caller to the signed-in user's parish, with its stored background when one was sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form, after the service stored the background.
        /// Request Flow: IConnectCardService.AddConnectCardAsync() -> IConnectCardRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId as the author (CreatedBy); the link, content and footer are sent as given (the procedure
        /// refuses those the type does not use); the procedure checks the roles, the fields of the type and the name in the parish, and writes the card and its
        /// audience in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ConnectCardSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="background">The stored background, or null.</param>
        /// <returns>The outcome.</returns>
        public async Task<ConnectCardSaveResult> AddAsync(ConnectCardDTO input, ConnectCardFileDTO? background)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var roles = ToRoleTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.One, roles);
            parameters.Add(Params.ConnectCard.TypeId, input.TypeId, DbType.Byte);
            AddCardParameters(parameters, input, background);
            var outcome = await dapperHandler.QuerySingleAsync<ConnectCardSaveResult>(StoredProcedure.ConnectCardManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a stored image of a Gallery Card the caller wrote.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of a Gallery Card, after the service stored the file.
        /// Request Flow: IConnectCardService.AddImageAsync() -> IConnectCardRepository.AddImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the author check and CreatedBy); the procedure checks the card and the count of images
        /// under a lock.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Seven (add image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new image identifier, or a ConnectCardSaveStatus.
        /// </remarks>
        /// <param name="input">The card, the file names and the size.</param>
        /// <returns>The outcome.</returns>
        public async Task<ConnectCardOutcomeResult> AddImageAsync(ConnectCardImageSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Seven, roles);
            parameters.Add(Params.Common.Id, input.CardId, DbType.Int32);
            parameters.Add(Params.ConnectCard.OriginalFileName, input.OriginalFileName, DbType.String, size: ConnectCardLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.ConnectCard.StoredFileName, input.StoredFileName, DbType.String, size: ConnectCardLimits.StoredFileNameMaxLength);
            parameters.Add(Params.ConnectCard.SizeBytes, input.SizeBytes, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ConnectCardOutcomeResult>(StoredProcedure.ConnectCardManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a card of the signed-in user's parish, and replaces or removes its background.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IConnectCardService.UpdateConnectCardAsync() -> IConnectCardRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it and refuses a caller who is neither the author nor the Pastor, P68); the
        /// type is the row's; without a new background the background parameters are not sent, so the procedure keeps the current one unless RemoveBackground
        /// is set; the audience is replaced in the same transaction; the procedure answers the replaced or removed background for the service to delete.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ConnectCardSaveStatus and the previous background file name (null when kept).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="background">The new stored background, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome and the replaced background.</returns>
        public async Task<ConnectCardSaveResult> UpdateAsync(ConnectCardUpdateDTO input, ConnectCardFileDTO? background)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var roles = ToRoleTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.Two, roles);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddCardParameters(parameters, input, background);
            parameters.Add(Params.ConnectCard.RemoveBackground, input.RemoveBackground, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ConnectCardSaveResult>(StoredProcedure.ConnectCardManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a card of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IConnectCardService.DeleteConnectCardAsync() -> IConnectCardRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it and refuses a caller who is neither the author nor the Pastor, P68); the
        /// background and the gallery images are kept with the soft-deleted row.
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ConnectCardSaveStatus.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ConnectCardOutcomeResult> DeleteAsync(int id)
        {
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Three, roles);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ConnectCardOutcomeResult>(StoredProcedure.ConnectCardManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes an image of a Gallery Card the caller wrote.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a gallery image.
        /// Request Flow: IConnectCardService.RemoveImageAsync() -> IConnectCardRepository.RemoveImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only an image of a live Gallery Card of the parish written by the caller is removed; the row is removed and its stored file name
        /// returned for the service to delete (the legacy deleted the file named in the query string).
        /// Repository Interaction: Runs StoredProcedure.ConnectCardManage with ActionId DefaultNumber.Eight (remove image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome and the stored file name.</returns>
        public async Task<ConnectCardImageDeleteResult> RemoveImageAsync(int cardId, int imageId)
        {
            using var roles = ToRoleTable([]);
            var parameters = Scope(DefaultNumber.Eight, roles);
            parameters.Add(Params.Common.Id, cardId, DbType.Int32);
            parameters.Add(Params.ConnectCard.ImageId, imageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ConnectCardImageDeleteResult>(StoredProcedure.ConnectCardManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish, the user and the role of the token, and the roles of the card.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="roles">The roles as Parish.ConnectCardAudienceType rows (empty for the actions that do not use them).</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, DataTable roles)
        {
            ArgumentNullException.ThrowIfNull(roles);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.ConnectCard.Audiences, roles.AsTableValuedParameter(StoredProcedure.ConnectCardAudienceType));
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the roles a card is shown to (Parish.ConnectCardAudienceType; each role once).
        /// </summary>
        /// <param name="roleIds">The roles.</param>
        /// <returns>The table to pass as StoredProcedure.ConnectCardAudienceType.</returns>
        public static DataTable ToRoleTable(IEnumerable<int> roleIds)
        {
            ArgumentNullException.ThrowIfNull(roleIds);
            var table = new DataTable();
            table.Columns.Add(nameof(ConnectCardBaseDTO.RoleIds), typeof(int));
            foreach (int roleId in roleIds.Distinct())
            {
                table.Rows.Add(roleId);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share: the name, the days, the link, content and footer as given, and the new background when one was stored.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="background">The stored background, or null.</param>
        public static void AddCardParameters(DynamicParameters parameters, ConnectCardBaseDTO input, ConnectCardFileDTO? background)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ConnectCardLimits.NameMaxLength);
            parameters.Add(Params.ConnectCard.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.ConnectCard.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.ConnectCard.Link, input.Link, DbType.String, size: ConnectCardLimits.LinkMaxLength);
            parameters.Add(Params.ConnectCard.Content, input.Content, DbType.String, size: ConnectCardLimits.UnboundedTextSize);
            parameters.Add(Params.ConnectCard.Footer, input.Footer, DbType.String, size: ConnectCardLimits.FooterMaxLength);
            if (background is not null)
            {
                parameters.Add(Params.ConnectCard.BackgroundOriginalName, background.OriginalFileName, DbType.String, size: ConnectCardLimits.OriginalFileNameMaxLength);
                parameters.Add(Params.ConnectCard.BackgroundStoredName, background.StoredFileName, DbType.String, size: ConnectCardLimits.StoredFileNameMaxLength);
            }
        }

        #endregion Helpers
    }
}
