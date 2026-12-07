namespace CatholicConnect.Event.API.Controllers.Contact
{
    /// <summary>
    /// API controller for the contact directory of the signed-in user's parish: the contacts, the active users of the parish and the favourites. Every action needs a
    /// signed-in user with the right on the Contact Directory feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IContactService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.ContactDirectory)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Contact.ControllerDescription)]
    public class ContactController(IContactService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the contacts of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contacts tab.
        /// Request Flow: Client API GET -> ContactController.GetContacts() -> IContactService.GetContactListAsync() -> Database.
        /// Validation Details: ContactQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.GetContactListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ContactResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Contact Directory feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetContacts)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.GetContactsSummary, Description = EventSwaggerOperationDocs.Contact.GetContactsDescription)]
        public async Task<IActionResult> GetContacts([FromQuery] ContactQueryDTO query)
        {
            return ApiResultArgs(await service.GetContactListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active users of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users tab.
        /// Request Flow: Client API GET -> ContactController.GetParishUsers() -> IContactService.GetParishUserListAsync() -> Database.
        /// Validation Details: ContactQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.GetParishUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParishUserContactResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Contact Directory feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetParishUsers)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.GetParishUsersSummary, Description = EventSwaggerOperationDocs.Contact.GetParishUsersDescription)]
        public async Task<IActionResult> GetParishUsers([FromQuery] ContactQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishUserListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one contact with the form options, or the options alone for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: Client API GET -> ContactController.GetContactById() -> IContactService.GetContactByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.GetContactByIdAsync().
        /// Response Details: Standard ResultArgs holding a ContactFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The contact identifier, or 0 for the blank form.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Contact Directory feature.</response>
        /// <response code="404">No such contact in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetContactById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.GetContactByIdSummary, Description = EventSwaggerOperationDocs.Contact.GetContactByIdDescription)]
        public async Task<IActionResult> GetContactById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetContactByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the contacts picked for an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The people in charge of the event form.
        /// Request Flow: Client API GET -> ContactController.GetEventContactList() -> IContactService.GetEventContactListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.GetEventContactListAsync().
        /// Response Details: Standard ResultArgs holding a list of EventContactResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The picked contacts.</returns>
        /// <response code="200">The contacts (empty for none).</response>
        /// <response code="403">No right on the Contact Directory feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventContactList)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.GetEventContactListSummary, Description = EventSwaggerOperationDocs.Contact.GetEventContactListDescription)]
        public async Task<IActionResult> GetEventContactList([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventContactListAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> ContactController.SaveContact() -> IContactService.AddContactAsync() -> Database.
        /// Validation Details: ContactDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.AddContactAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The contact.</param>
        /// <returns>The new contact identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="409">A contact of the parish has this e-mail.</response>
        /// <response code="422">The category is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveContact)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.SaveContactSummary, Description = EventSwaggerOperationDocs.Contact.SaveContactDescription)]
        public async Task<IActionResult> SaveContact([FromBody] ContactDTO input)
        {
            return ApiResultArgs(await service.AddContactAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Replaces the contacts picked for an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the people in charge of the event.
        /// Request Flow: Client API POST -> ContactController.SaveEventContacts() -> IContactService.SaveEventContactsAsync() -> Database.
        /// Validation Details: EventContactsDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.SaveEventContactsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event and the picked contacts.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="422">A contact is not of the parish, or more than 50 contacts.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveEventContacts)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.SaveEventContactsSummary, Description = EventSwaggerOperationDocs.Contact.SaveEventContactsDescription)]
        public async Task<IActionResult> SaveEventContacts([FromBody] EventContactsDTO input)
        {
            return ApiResultArgs(await service.SaveEventContactsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> ContactController.UpdateContact() -> IContactService.UpdateContactAsync() -> Database.
        /// Validation Details: ContactDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.UpdateContactAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The contact.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="404">No such contact in the parish.</response>
        /// <response code="409">Another contact of the parish has this e-mail.</response>
        /// <response code="422">The category is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateContact)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.UpdateContactSummary, Description = EventSwaggerOperationDocs.Contact.UpdateContactDescription)]
        public async Task<IActionResult> UpdateContact([FromQuery] int id, [FromBody] ContactDTO input)
        {
            return ApiResultArgs(await service.UpdateContactAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the favourite flag of a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a contact row.
        /// Request Flow: Client API PUT -> ContactController.SetContactFavourite() -> IContactService.SetContactFavouriteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.SetContactFavouriteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="404">No such contact in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetContactFavourite)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.SetContactFavouriteSummary, Description = EventSwaggerOperationDocs.Contact.SetContactFavouriteDescription)]
        public async Task<IActionResult> SetContactFavourite([FromQuery] int id, [FromQuery] bool isFavourite)
        {
            return ApiResultArgs(await service.SetContactFavouriteAsync(id, isFavourite), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the favourite flag of a user of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a Parish Users row.
        /// Request Flow: Client API PUT -> ContactController.SetUserFavourite() -> IContactService.SetUserFavouriteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.SetUserFavouriteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="404">No such active user in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetUserFavourite)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.SetUserFavouriteSummary, Description = EventSwaggerOperationDocs.Contact.SetUserFavouriteDescription)]
        public async Task<IActionResult> SetUserFavourite([FromQuery] int userId, [FromQuery] bool isFavourite)
        {
            return ApiResultArgs(await service.SetUserFavouriteAsync(userId, isFavourite), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a contact.
        /// Request Flow: Client API DELETE -> ContactController.DeleteContact() -> IContactService.DeleteContactAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Contact Directory feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IContactService.DeleteContactAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Contact Directory feature.</response>
        /// <response code="404">No such contact in the parish.</response>
        /// <response code="409">A checklist task is assigned to the contact.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteContact)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Contact.DeleteContactSummary, Description = EventSwaggerOperationDocs.Contact.DeleteContactDescription)]
        public async Task<IActionResult> DeleteContact([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteContactAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
