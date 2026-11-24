namespace CatholicConnect.Event.Infrastructure.Interfaces.Contact
{
    /// <summary>
    /// Repository interface of the contact directory of a parish (Event.usp_Contact_Manage, script 100).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by ContactService; the parish and the user come from UserContextData, never from the caller.
    /// </summary>
    public interface IContactRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the contacts of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contacts tab. Request Flow: IContactService -> IContactRepository.GetContactListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Favourites first, then the sort; prefix search. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Five.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<ContactResult>> GetContactListAsync(ContactQueryDTO query);

        /// <summary>
        /// Reads one page of the active users of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users tab. Request Flow: IContactService -> IContactRepository.GetParishUserListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Favourites first, then the sort; prefix search. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Six.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<ParishUserContactResult>> GetParishUserListAsync(ContactQueryDTO query);

        /// <summary>
        /// Reads one contact with the form options, or the options alone for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms. Request Flow: IContactService -> IContactRepository.GetContactByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: The contact is null for id 0 or a contact of another parish. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Four.
        /// Response Details: The form.
        /// </remarks>
        /// <param name="id">The contact identifier, or 0.</param>
        /// <returns>The form.</returns>
        Task<ContactFormResult> GetContactByIdAsync(int id);

        /// <summary>
        /// Reads the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The people in charge of the event form. Request Flow: IContactService -> IContactRepository.GetEventContactListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Only for an event of the parish; ordered by first name, last name, id. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Ten.
        /// Response Details: The contacts (empty for none or for an event of another parish).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The picked contacts.</returns>
        Task<List<EventContactResult>> GetEventContactListAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form. Request Flow: IContactService -> IContactRepository.AddContactAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the category and the e-mail. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.One.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="input">The contact.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddContactAsync(ContactDTO input);

        /// <summary>
        /// Replaces the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the people in charge of the event. Request Flow: IContactService -> IContactRepository.SaveEventContactsAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: One transaction in the procedure; the event and the contacts must be of the parish. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row: 1, or -3, -4, -5 (EventContactSaveStatus).
        /// </remarks>
        /// <param name="input">The event and the picked contacts.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SaveEventContactsAsync(EventContactsDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form. Request Flow: IContactService -> IContactRepository.UpdateContactAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: As the insert; the favourite flag is kept. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Two.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The contact.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateContactAsync(int id, ContactDTO input);

        /// <summary>
        /// Sets the favourite flag of a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a contact row. Request Flow: IContactService -> IContactRepository.SetContactFavouriteAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Sets the flag. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row: 1, or 0 when the contact is not of the parish.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetContactFavouriteAsync(int id, bool isFavourite);

        /// <summary>
        /// Sets the favourite flag of a user of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a Parish Users row. Request Flow: IContactService -> IContactRepository.SetUserFavouriteAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Adds or removes the row of Event.ContactUserFavourite. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Eight.
        /// Response Details: The outcome row: 1, or 0 when the user is not an active user of the parish.
        /// </remarks>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetUserFavouriteAsync(int userId, bool isFavourite);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a contact. Request Flow: IContactService -> IContactRepository.DeleteContactAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Hard delete. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1, or 0 when the contact is not of the parish.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteContactAsync(int id);

        #endregion DELETE Methods
    }
}
