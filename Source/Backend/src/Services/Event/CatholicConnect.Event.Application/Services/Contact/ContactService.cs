namespace CatholicConnect.Event.Application.Services.Contact
{
    /// <summary>
    /// Business-logic implementation of IContactService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Contact Directory, maps the typed procedure outcomes (OperationsSaveStatus) to catalog messages and explicit status codes
    ///   and logs failures; the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class ContactService(IContactRepository repository, UserContextData userContext, ILogger<ContactService> logger): IContactService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the contacts of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Contacts tab.
        /// Request Flow: ContactController.GetContacts() -> ContactService.GetContactListAsync() -> IContactRepository.GetContactListAsync().
        /// Validation Details: ContactQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given (favourites first, then the sort; prefix search); an empty page is a normal answer.
        /// Repository Interaction: Calls IContactRepository.GetContactListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetContactListAsync(ContactQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetContactListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetContactsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active users of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Users tab (read only; replaces the legacy volunteers, decision EV9).
        /// Request Flow: ContactController.GetParishUsers() -> ContactService.GetParishUserListAsync() -> IContactRepository.GetParishUserListAsync().
        /// Validation Details: ContactQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given (favourites first, then the sort; prefix search); an empty page is a normal answer.
        /// Repository Interaction: Calls IContactRepository.GetParishUserListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishUserListAsync(ContactQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetParishUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetContactsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one contact with the form options, or the options alone for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms (the categories of the parish).
        /// Request Flow: ContactController.GetContactById() -> ContactService.GetContactByIdAsync() -> IContactRepository.GetContactByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An id above 0 whose contact is not of the parish answers NotFound with "No record found.".
        /// Repository Interaction: Calls IContactRepository.GetContactByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the ContactFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The contact identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetContactByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var form = await repository.GetContactByIdAsync(id);
                    bool found = id <= 0 || form.Contact is not null;
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? form : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetContactByIdFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the people in charge of the event form.
        /// Request Flow: ContactController.GetEventContactList() -> ContactService.GetEventContactListAsync() -> IContactRepository.GetEventContactListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The list is read as given; an event that is not of the parish gives an empty list.
        /// Repository Interaction: Calls IContactRepository.GetEventContactListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetEventContactListAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetEventContactListAsync(eventId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventContactListFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ContactController.SaveContact() -> ContactService.AddContactAsync() -> IContactRepository.AddContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully.", Conflict for an e-mail already used by a contact of the parish
        /// (any letter case), UnprocessableEntity for a category that is not of the parish or an event that is not of the parish (-3).
        /// Repository Interaction: Calls IContactRepository.AddContactAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The contact.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddContactAsync(ContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddContactAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.ContactEmailExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.NotFound or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Completed or OperationsSaveStatus.Limit or OperationsSaveStatus.ModuleDisabled or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline or OperationsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveContactFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the contacts picked for an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the people in charge of the event.
        /// Request Flow: ContactController.SaveEventContacts() -> ContactService.SaveEventContactsAsync() -> IContactRepository.SaveEventContactsAsync().
        /// Validation Details: EventContactsDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (EventContactSaveStatus) to catalog messages and explicit status codes.
        /// Repository Interaction: Calls IContactRepository.SaveEventContactsAsync().
        /// Response Details: Success with "Saved successfully."; UnAuthorized; NotFound (event); UnprocessableEntity (contact, too many); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event and the picked contacts.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveEventContactsAsync(EventContactsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SaveEventContactsAsync(input);
                    (result.StatusCode, result.StatusMessage) = (EventContactSaveStatus)saved.Result switch
                    {
                        EventContactSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        EventContactSaveStatus.EventNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventContactSaveStatus.ContactInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.ContactPickInvalid),
                        EventContactSaveStatus.TooMany => (ErrorCodes.UnprocessableEntity, EventMessages.ContactPickTooMany),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveEventContactsFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ContactController.UpdateContact() -> ContactService.UpdateContactAsync() -> IContactRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound for a contact that is not of the parish, Conflict for an e-mail
        /// already used, UnprocessableEntity for a category that is not of the parish; the favourite flag is kept.
        /// Repository Interaction: Calls IContactRepository.UpdateContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="input">The contact.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateContactAsync(int id, ContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.UpdateContactAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.ContactEmailExists),
                        OperationsSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid),
                        OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Completed or OperationsSaveStatus.Limit or OperationsSaveStatus.ModuleDisabled or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateContactFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the favourite flag of a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a contact row.
        /// Request Flow: ContactController.SetContactFavourite() -> ContactService.SetContactFavouriteAsync() -> IContactRepository.SetContactFavouriteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Updated successfully."; a contact that is not of the parish answers NotFound with "No record found.".
        /// Repository Interaction: Calls IContactRepository.SetContactFavouriteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetContactFavouriteAsync(int id, bool isFavourite)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SetContactFavouriteAsync(id, isFavourite);
                    bool done = (OperationsSaveStatus)saved.Result == OperationsSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateContactFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the favourite flag of a user of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a Parish Users row.
        /// Request Flow: ContactController.SetUserFavourite() -> ContactService.SetUserFavouriteAsync() -> IContactRepository.SetUserFavouriteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Updated successfully."; a user who is not an active user of the parish answers NotFound with "No record found.".
        /// Repository Interaction: Calls IContactRepository.SetUserFavouriteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="userId">The user identifier.</param>
        /// <param name="isFavourite">True to mark a favourite.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetUserFavouriteAsync(int userId, bool isFavourite)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SetUserFavouriteAsync(userId, isFavourite);
                    bool done = (OperationsSaveStatus)saved.Result == OperationsSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateContactFailed, userId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a contact.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a contact.
        /// Request Flow: ContactController.DeleteContact() -> ContactService.DeleteContactAsync() -> IContactRepository.DeleteContactAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; a contact that is not of the parish answers NotFound with "No record found."; a contact that a checklist task is assigned to answers Conflict with "This contact is assigned to a checklist task and cannot be deleted. Assign the task to someone else first." (test report D70).
        /// Repository Interaction: Calls IContactRepository.DeleteContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The contact identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteContactAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteContactAsync(id);
                    var status = (ContactDeleteStatus)deleted.Result;
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ContactDeleteStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ContactDeleteStatus.InUse => (ErrorCodes.Conflict, EventMessages.ContactInUse),
                        ContactDeleteStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteContactFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
