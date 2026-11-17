namespace CatholicConnect.Donor.Application.Services.InHand
{
    /// <summary>
    /// Business-logic implementation of IInHandService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IInHandRepository, and the slice A repositories IEventRepository and ICategoryRepository for the event and category pickers and
    ///   the items of an event (not duplicated in SQL), maps the outcome codes of Donor.usp_InHand_Manage (DonationOutcome) to a status and a
    ///   catalog message, and owns every ResultArgs. A failed save is never reported as saved (legacy defect 3).
    /// </summary>
    public class InHandService(IInHandRepository repository, IEventRepository eventRepository, ICategoryRepository categoryRepository, UserContextData userContext, ILogger<InHandService> logger): IInHandService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the In Hand form.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the in-hand form (legacy GetInhandDetails without an event).
        /// Request Flow: InHandController.GetFormData() -> InHandService.GetFormDataAsync() -> repositories.
        /// Validation Details: None.
        /// Business Logic: Donors and groups (usp_InHand_Manage 2), fund-raising events not deleted (usp_Event_Manage 9), the organisation's and the
        /// global categories (usp_Category_Manage 6).
        /// Repository Interaction: IInHandRepository.GetPeopleAsync(), IEventRepository.GetPickerAsync(false), ICategoryRepository.GetPickerAsync().
        /// Response Details: Success with an InHandFormResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the lists.</returns>
        public async Task<ResultArgs> GetFormDataAsync()
        {
            var result = new ResultArgs();
            try
            {
                var (donors, groups) = await repository.GetPeopleAsync();
                var events = await eventRepository.GetPickerAsync(false);
                var categories = await categoryRepository.GetPickerAsync();
                result.ResultData = new InHandFormResult { Donors = donors, Groups = groups, Events = events, Categories = categories };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetInHandFormFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the joined members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Member select (legacy fetchgroupmembers, no organisation check).
        /// Request Flow: InHandController.GetGroupMembers() -> InHandService.GetGroupMembersAsync() -> IInHandRepository.GetGroupMembersAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation's, a deleted or an unknown group is NotFound.
        /// Repository Interaction: Calls IInHandRepository.GetGroupMembersAsync() (Donor.usp_InHand_Manage ActionId 3).
        /// Response Details: Success with the members; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the members.</returns>
        public async Task<ResultArgs> GetGroupMembersAsync(int groupId)
        {
            var result = new ResultArgs();
            try
            {
                var members = await repository.GetGroupMembersAsync(groupId);
                if (members is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = members;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetInHandFormFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the offered items of a fund-raising event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Kind Gifts table (legacy GetInhandDetails with an event, no organisation check, deactivated items offered: defect 21).
        /// Request Flow: InHandController.GetEventItems() -> InHandService.GetEventItemsAsync() -> IEventRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: The event must be a not-deleted event of the organisation (the get of slice A) and fund-raising; only active items
        /// are offered. An empty list means a free-text gift.
        /// Repository Interaction: Calls IEventRepository.GetByIdAsync() (Donor.usp_Event_Manage ActionId 4).
        /// Response Details: Success with the items; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the items.</returns>
        public async Task<ResultArgs> GetEventItemsAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var detail = await eventRepository.GetByIdAsync(eventId);
                if (detail is null || !detail.IsFundRaising)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = detail.Items.Where(item => item.IsActive).Select(item => new InHandItemResult { ItemId = item.ItemId, ItemName = item.ItemName, RequiredQuantity = item.RequiredQuantity }).ToList();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetInHandFormFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an in-hand donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the In Hand form (legacy SaveInHandsByAdmin, a GET; its CATCH swallowed errors and reported success, defect 3).
        /// Request Flow: InHandController.Create() -> InHandService.CreateAsync() -> IInHandRepository.CreateAsync().
        /// Validation Details: InHandCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Created "Saved Successfully."; ExistingDonor Success with the
        /// existing-account message (the donation is on that account, no password is set); NotFound NotFound; InvalidReference
        /// UnprocessableEntity "The In-Kind Items Are Not Valid For This Event."; AccountUnavailable UnprocessableEntity; any other code
        /// InternalServerError "Failed To Save Record.". An exception is InternalServerError: nothing was saved.
        /// Repository Interaction: Calls IInHandRepository.CreateAsync() (Donor.usp_InHand_Manage ActionId 1).
        /// Response Details: ResultArgs with an InHandSaveResult on Created and Success.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(InHandCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case DonationOutcome.ExistingDonor:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.InHandExistingDonor;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.InvalidReference:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.InHandItemsInvalid;
                        break;
                    case DonationOutcome.AccountUnavailable:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.AccountUnavailable;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveInHandFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
