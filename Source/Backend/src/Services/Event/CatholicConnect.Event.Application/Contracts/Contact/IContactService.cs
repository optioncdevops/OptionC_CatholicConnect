namespace CatholicConnect.Event.Application.Contracts.Contact
{
    /// <summary>
    /// Service interface for the contact directory of a parish in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Contact Directory (the Contacts and Parish Users tabs, the contact form, the favourites); every method answers a
    ///   ResultArgs with an explicit status code and a catalog message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IContactService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the contacts of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Contacts tab.
        /// Request Flow: ContactController.GetContacts() -> IContactService.GetContactListAsync() -> IContactRepository.GetContactListAsync().
        /// Validation Details: ContactQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Favourites first, then the sort.
        /// Repository Interaction: Calls IContactRepository.GetContactListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetContactListAsync(ContactQueryDTO query);

        /// <summary>
        /// Returns one page of the active users of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Users tab.
        /// Request Flow: ContactController.GetParishUsers() -> IContactService.GetParishUserListAsync() -> IContactRepository.GetParishUserListAsync().
        /// Validation Details: ContactQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Favourites first, then the sort.
        /// Repository Interaction: Calls IContactRepository.GetParishUserListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishUserListAsync(ContactQueryDTO query);

        /// <summary>
        /// Returns one contact with the form options, or the options alone for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: ContactController.GetContactById() -> IContactService.GetContactByIdAsync() -> IContactRepository.GetContactByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An id above 0 that is not a contact of the parish answers NotFound.
        /// Repository Interaction: Calls IContactRepository.GetContactByIdAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The contact identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetContactByIdAsync(int id);

        /// <summary>
        /// Returns the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the people in charge of the event form.
        /// Request Flow: ContactController.GetEventContactList() -> IContactService.GetEventContactListAsync() -> IContactRepository.GetEventContactListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event that is not of the parish gives an empty list.
        /// Repository Interaction: Calls IContactRepository.GetEventContactListAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        Task<ResultArgs> GetEventContactListAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ContactController.SaveContact() -> IContactService.AddContactAsync() -> IContactRepository.AddContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, Conflict (e-mail) or UnprocessableEntity (category).
        /// Repository Interaction: Calls IContactRepository.AddContactAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The contact.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddContactAsync(ContactDTO input);

        /// <summary>
        /// Replaces the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the people in charge of the event.
        /// Request Flow: ContactController.SaveEventContacts() -> IContactService.SaveEventContactsAsync() -> IContactRepository.SaveEventContactsAsync().
        /// Validation Details: EventContactsDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound (event) or UnprocessableEntity (a contact, too many contacts).
        /// Repository Interaction: Calls IContactRepository.SaveEventContactsAsync().
        /// Response Details: Success with "Saved successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The event and the picked contacts.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveEventContactsAsync(EventContactsDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ContactController.UpdateContact() -> IContactService.UpdateContactAsync() -> IContactRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, and NotFound for a contact that is not of the parish.
        /// Repository Interaction: Calls IContactRepository.UpdateContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The contact.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateContactAsync(int id, ContactDTO input);

        /// <summary>
        /// Sets the favourite flag of a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a contact row.
        /// Request Flow: ContactController.SetContactFavourite() -> IContactService.SetContactFavouriteAsync() -> IContactRepository.SetContactFavouriteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A contact that is not of the parish answers NotFound.
        /// Repository Interaction: Calls IContactRepository.SetContactFavouriteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetContactFavouriteAsync(int id, bool isFavourite);

        /// <summary>
        /// Sets the favourite flag of a user of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a Parish Users row.
        /// Request Flow: ContactController.SetUserFavourite() -> IContactService.SetUserFavouriteAsync() -> IContactRepository.SetUserFavouriteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A user who is not an active user of the parish answers NotFound.
        /// Repository Interaction: Calls IContactRepository.SetUserFavouriteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetUserFavouriteAsync(int userId, bool isFavourite);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a contact.
        /// Request Flow: ContactController.DeleteContact() -> IContactService.DeleteContactAsync() -> IContactRepository.DeleteContactAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A contact that is not of the parish answers NotFound.
        /// Repository Interaction: Calls IContactRepository.DeleteContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteContactAsync(int id);

        #endregion DELETE Methods
    }
}
