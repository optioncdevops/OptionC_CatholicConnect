namespace CatholicConnect.Donor.API.Controllers.Wishlist
{
    /// <summary>
    /// API controller for My Wishlist of the signed-in donor (legacy AddWishList, donor-wishlist, remove-donor-wishlist, check-wishlist-exists and
    /// update-wishlist; D-A.30, D-A.41): add and remove an event, the list with Goal and Raised, the count, and the payment of chosen rows, each
    /// saved as a one-time donation and charged through the payment gateway. Donor only; the donor is always the token's user and the role is
    /// re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - IWishlistService reads and changes the wishlist, pays its rows and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Wishlist.ControllerDescription)]
    public class WishlistController(IWishlistService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's wishlist with his joined groups.
        /// </summary>
        /// <remarks>
        /// Purpose: My Wishlist.
        /// Request Flow: Client API GET -> WishlistController.GetList() -> IWishlistService.GetListAsync() -> Database.
        /// Validation Details: WishlistQueryDTOValidator runs before the action (paging).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWishlistService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a WishlistPagedResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Wishlist.GetListSummary, Description = DonorSwaggerOperationDocs.Wishlist.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] WishlistQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the number of events on the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: The "events in your wishlist" check.
        /// Request Flow: Client API GET -> WishlistController.GetCount() -> IWishlistService.GetCountAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWishlistService.GetCountAsync().
        /// Response Details: Standard ResultArgs holding a WishlistCountResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The count.</returns>
        /// <response code="200">The count.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCount)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Wishlist.GetCountSummary, Description = DonorSwaggerOperationDocs.Wishlist.GetCountDescription)]
        public async Task<IActionResult> GetCount()
        {
            return ApiResultArgs(await service.GetCountAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: Interested on an event card.
        /// Request Flow: Client API POST -> WishlistController.Add() -> IWishlistService.AddAsync() -> Database.
        /// Validation Details: WishlistAddDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWishlistService.AddAsync().
        /// Response Details: Standard ResultArgs holding a WishlistSaveResult with status 201, 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Added (or a removed row restored).</response>
        /// <response code="200">Already on the wishlist; nothing changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event is not a fund-raising event of the caller's organisations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Add)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Wishlist.AddSummary, Description = DonorSwaggerOperationDocs.Wishlist.AddDescription)]
        public async Task<IActionResult> Add([FromBody] WishlistAddDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Pays rows of the caller's wishlist, each as a one-time donation charged through the payment gateway.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on My Wishlist.
        /// Request Flow: Client API POST -> WishlistController.Pay() -> IWishlistService.PayAsync() -> Database and payment gateway.
        /// Validation Details: WishlistPayDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWishlistService.PayAsync().
        /// Response Details: Standard ResultArgs holding a WishlistPayResult with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The summary per row.</returns>
        /// <response code="201">The rows were saved and charged (funded, processing, or some not successful).</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">An event or a group is not the caller's.</response>
        /// <response code="422">An organisation cannot take the payment, or every row was rejected (with the summary).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Pay)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Wishlist.PaySummary, Description = DonorSwaggerOperationDocs.Wishlist.PayDescription)]
        public async Task<IActionResult> Pay([FromBody] WishlistPayDTO input)
        {
            return ApiResultArgs(await service.PayAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a row of the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove on My Wishlist.
        /// Request Flow: Client API DELETE -> WishlistController.Remove() -> IWishlistService.RemoveAsync() -> Database.
        /// Validation Details: WishlistKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWishlistService.RemoveAsync().
        /// Response Details: Standard ResultArgs holding a WishlistSaveResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The wishlist row (query string).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The row is not a listed row of the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Remove)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Wishlist.RemoveSummary, Description = DonorSwaggerOperationDocs.Wishlist.RemoveDescription)]
        public async Task<IActionResult> Remove([FromQuery] WishlistKeyDTO key)
        {
            return ApiResultArgs(await service.RemoveAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
