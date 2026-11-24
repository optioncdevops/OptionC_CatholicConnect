namespace CatholicConnect.Event.Infrastructure.Repositories.Contact
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IContactRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Contact_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ContactRepository(IDapperHandler dapperHandler, UserContextData userContext): IContactRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the contacts of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contacts tab of the Contact Directory.
        /// Request Flow: IContactService.GetContactListAsync() -> ContactRepository.GetContactListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and the optional event filter as given; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Five (contacts) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ContactResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ContactResult>> GetContactListAsync(ContactQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ContactManage, parameters, async grid => new PagedResult<ContactResult>
            {
                Items = [.. await grid.ReadAsync<ContactResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the active users of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users tab of the Contact Directory (read only; replaces the legacy volunteers, decision EV9).
        /// Request Flow: IContactService.GetParishUserListAsync() -> ContactRepository.GetParishUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Six (parish users) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishUserContactResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishUserContactResult>> GetParishUserListAsync(ContactQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ContactManage, parameters, async grid => new PagedResult<ParishUserContactResult>
            {
                Items = [.. await grid.ReadAsync<ParishUserContactResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one contact with the form options, or the options alone for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms of a contact.
        /// Request Flow: IContactService.GetContactByIdAsync() -> ContactRepository.GetContactByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the contact (null for id 0 or a contact of another parish) and the categories of the parish.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A ContactFormResult.
        /// </remarks>
        /// <param name="id">The contact identifier, or 0 for the blank form.</param>
        /// <returns>The form.</returns>
        public async Task<ContactFormResult> GetContactByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.ContactManage, parameters, async grid => new ContactFormResult
            {
                Contact = await grid.ReadFirstOrDefaultAsync<ContactDetailResult>(),
                Categories = [.. await grid.ReadAsync<EventLookupResult>()]
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The people in charge of the event form. Request Flow: IContactService -> ContactRepository.GetEventContactListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Only for an event of the parish; ordered by first name, last name, id. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Ten.
        /// Response Details: The contacts (empty for none or for an event of another parish).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The picked contacts.</returns>
        public async Task<List<EventContactResult>> GetEventContactListAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var contacts = await dapperHandler.QueryAsync<EventContactResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return [.. contacts];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IContactService.AddContactAsync() -> ContactRepository.AddContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event (an event of the parish), the category (node 2 of the parish) and the e-mail (unique in the parish and event in any letter case); the creator is the
        /// signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="input">The contact.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddContactAsync(ContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: ContactLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: ContactLimits.NameMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Contact.Company, input.Company, DbType.String, size: ContactLimits.CompanyMaxLength);
            parameters.Add(Params.Common.JobTitle, input.JobTitle, DbType.String, size: ContactLimits.JobTitleMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ContactLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: ContactLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: ContactLimits.NotesMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Replaces the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the people in charge of the event. Request Flow: IContactService -> ContactRepository.SaveEventContactsAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: One transaction in the procedure; the event and the contacts must be of the parish. Repository Interaction: StoredProcedure.ContactManage, ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row: 1, or -3, -4, -5 (EventContactSaveStatus).
        /// </remarks>
        /// <param name="input">The event and the picked contacts.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SaveEventContactsAsync(EventContactsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Contact.ContactIds, ConversionHelper.ToCommaList(input.ContactIds), DbType.String, size: ContactLimits.EventContactIdsMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IContactService.UpdateContactAsync() -> ContactRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: As the insert, for a contact of the parish; the favourite flag is kept; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The contact.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateContactAsync(int id, ContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: ContactLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: ContactLimits.NameMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Contact.Company, input.Company, DbType.String, size: ContactLimits.CompanyMaxLength);
            parameters.Add(Params.Common.JobTitle, input.JobTitle, DbType.String, size: ContactLimits.JobTitleMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ContactLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: ContactLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: ContactLimits.NotesMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the favourite flag of a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a contact row.
        /// Request Flow: IContactService.SetContactFavouriteAsync() -> ContactRepository.SetContactFavouriteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets the flag of a contact of the parish; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Seven (set contact favourite) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetContactFavouriteAsync(int id, bool isFavourite)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Contact.IsFavourite, isFavourite, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the favourite flag of a user of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a Parish Users row.
        /// Request Flow: IContactService.SetUserFavouriteAsync() -> ContactRepository.SetUserFavouriteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure adds or removes the per-parish row of Event.ContactUserFavourite for an active user of the parish.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Eight (set user favourite) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetUserFavouriteAsync(int userId, bool isFavourite)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Contact.ContactUserId, userId, DbType.Int32);
            parameters.Add(Params.Contact.IsFavourite, isFavourite, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a contact.
        /// Request Flow: IContactService.DeleteContactAsync() -> ContactRepository.DeleteContactAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete of a contact of the parish (nothing refers to a contact).
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteContactAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ContactManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
