namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the member novenas of the Parish microservice (Novenas tab of the Prayer page, feature 131). Every signed-in parish user with the right lists the
    /// novenas, joins one with a reminder and an intention, checks off each day and leaves it again; the parish and the user are the token's.
    /// Service Responsibility:
    /// - INovenaService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The novena service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Novena.ControllerDescription)]
    public class NovenaController(INovenaService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the novenas with the caller's progress.
        /// </summary>
        /// <remarks>
        /// Purpose: The novena cards of the Novenas tab.
        /// Request Flow: Client API GET -> NovenaController.GetNovenas() -> INovenaService.GetNovenasAsync() -> Database.
        /// Validation Details: NovenaQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaService.GetNovenasAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of NovenaResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNovenas)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Novena.GetNovenasSummary, Description = ParishSwaggerOperationDocs.Novena.GetNovenasDescription)]
        public async Task<IActionResult> GetNovenas([FromQuery] NovenaQueryDTO query)
        {
            return ApiResultArgs(await service.GetNovenasAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Joins a novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Join Novena button with its reminder time and intention.
        /// Request Flow: Client API POST -> NovenaController.JoinNovena() -> INovenaService.JoinAsync() -> Database.
        /// Validation Details: NovenaJoinDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaService.JoinAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Joined.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The novena is not available.</response>
        /// <response code="409">The caller already joined the novena.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.JoinNovena)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Novena.JoinNovenaSummary, Description = ParishSwaggerOperationDocs.Novena.JoinNovenaDescription)]
        public async Task<IActionResult> JoinNovena([FromBody] NovenaJoinDTO input)
        {
            return ApiResultArgs(await service.JoinAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks a day of a joined novena off, or takes the check away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The numbered day buttons of a novena.
        /// Request Flow: Client API POST -> NovenaController.CheckNovenaDay() -> INovenaService.CheckDayAsync() -> Database.
        /// Validation Details: NovenaDayDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaService.CheckDayAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The novena and the day.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The day was checked or unchecked.</response>
        /// <response code="400">The body values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The day is not a day of the novena.</response>
        /// <response code="422">The caller has not joined the novena, or the day has not come yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CheckNovenaDay)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Novena.CheckNovenaDaySummary, Description = ParishSwaggerOperationDocs.Novena.CheckNovenaDayDescription)]
        public async Task<IActionResult> CheckNovenaDay([FromBody] NovenaDayDTO input)
        {
            return ApiResultArgs(await service.CheckDayAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reminder time and the intention of a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of a joined novena.
        /// Request Flow: Client API PUT -> NovenaController.UpdateNovenaJoin() -> INovenaService.UpdateJoinAsync() -> Database.
        /// Validation Details: NovenaJoinDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaService.UpdateJoinAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The novena, the reminder time and the intention.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The caller has not joined the novena.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateNovenaJoin)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Novena.UpdateNovenaJoinSummary, Description = ParishSwaggerOperationDocs.Novena.UpdateNovenaJoinDescription)]
        public async Task<IActionResult> UpdateNovenaJoin([FromBody] NovenaJoinDTO input)
        {
            return ApiResultArgs(await service.UpdateJoinAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Leaves a joined novena.
        /// </summary>
        /// <remarks>
        /// Purpose: The Leave action of a joined novena.
        /// Request Flow: Client API DELETE -> NovenaController.LeaveNovena() -> INovenaService.LeaveAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INovenaService.LeaveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The novena identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Left.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The caller has not joined the novena.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.LeaveNovena)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Novena.LeaveNovenaSummary, Description = ParishSwaggerOperationDocs.Novena.LeaveNovenaDescription)]
        public async Task<IActionResult> LeaveNovena([FromQuery] int id)
        {
            return ApiResultArgs(await service.LeaveAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
