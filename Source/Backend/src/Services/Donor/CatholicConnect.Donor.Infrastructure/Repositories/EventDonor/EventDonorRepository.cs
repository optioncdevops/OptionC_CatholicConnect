namespace CatholicConnect.Donor.Infrastructure.Repositories.EventDonor
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventDonorRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_EventDonor_Manage ActionIds 1 to 3 through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and
    ///   @RoleId of UserContextData (the token, its role re-checked by DonorRoleAccessFilter); no donor or organisation id comes from the request
    ///   (legacy defect 9), and the procedure decides which events the caller may see.
    /// </summary>
    public class EventDonorRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventDonorRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the event cards of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor Events page (legacy GetEventInformation with the donor from the browser).
        /// Request Flow: EventDonorService -> EventDonorRepository.GetEventsAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; EventDonorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the shown status, the search, paging and sort; result set 1 the page (each row with IsInWishlist
        /// and WishlistId of the token's user, script 049), 2 the count.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DonorEventCardResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the shown status.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DonorEventCardResult>> GetEventsAsync(EventDonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.StatusId, query.StatusId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventDonorManage, parameters, async grid => new PagedResult<DonorEventCardResult> { Items = [.. await grid.ReadAsync<DonorEventCardResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the details of an event the caller may see, with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Details (legacy get-explore-event-details for any event, defect 13).
        /// Request Flow: EventDonorService -> EventDonorRepository.GetEventDetailsAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; EventDonorKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller, his organisation and role and the event; result set 1 the event (no row when the caller may not see
        /// it; with IsInWishlist of the token's user, script 048, and its WishlistId, script 049), 2 its images.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The details with the images, or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The details, or null.</returns>
        public async Task<DonorEventDetailResult?> GetEventDetailsAsync(EventDonorKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventDonorManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<DonorEventDetailResult>();
                var images = await grid.ReadAsync<DonorEventImageResult>();
                header?.Images = [.. images];
                return header;
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Returns the file name of an image of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: EventDonor/GetImage (the event images for donors; Event/GetImage is Admin only).
        /// Request Flow: EventDonorService.GetImageAsync() -> EventDonorRepository.GetImageFileNameAsync() -> Donor.usp_EventDonor_Manage.
        /// Validation Details: None; EventDonorImageDTOValidator ran before the action.
        /// Business Logic: Passes the caller, his organisation and role, the event and the image.
        /// Repository Interaction: Donor.usp_EventDonor_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The file name, or null when the image is unknown or its event not one the caller may see.
        /// </remarks>
        /// <param name="key">The event and the image.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<StoredFileResult?> GetImageFileNameAsync(EventDonorImageDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            parameters.Add(Params.Common.EventImageId, key.ImageId, DbType.Int32);
            var stored = await dapperHandler.QueryFirstOrDefaultAsync<StoredFileResult>(StoredProcedure.EventDonorManage, parameters, CommandType.StoredProcedure);
            return stored;
        }

        #endregion GET Methods
    }
}
