namespace CatholicConnect.Donor.Application.Contracts.InHand
{
    /// <summary>
    /// Service contract of the in-hand donations of the Admin (legacy In Hand Cash/Gift/Check, D-A.23).
    /// Acts as the business-logic layer between InHandController and IInHandRepository (with IEventRepository and ICategoryRepository for the
    /// event and category pickers of slice A).
    /// </summary>
    public interface IInHandService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the In Hand form: donors, groups, fund-raising events and categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the in-hand form and the donor / group filters of the donation lists.
        /// Request Flow: InHandController.GetFormData() -> IInHandService.GetFormDataAsync() -> repositories.
        /// Validation Details: None.
        /// Business Logic: Events from usp_Event_Manage 9 (not deleted), categories from usp_Category_Manage 6.
        /// Repository Interaction: IInHandRepository.GetPeopleAsync(), IEventRepository.GetPickerAsync(), ICategoryRepository.GetPickerAsync().
        /// Response Details: ResultArgs with an InHandFormResult, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the lists.</returns>
        Task<ResultArgs> GetFormDataAsync();

        /// <summary>
        /// Returns the joined members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Member select.
        /// Request Flow: InHandController.GetGroupMembers() -> IInHandService.GetGroupMembersAsync() -> IInHandRepository.GetGroupMembersAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation's group is NotFound.
        /// Repository Interaction: Calls IInHandRepository.GetGroupMembersAsync().
        /// Response Details: ResultArgs with the members, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the members.</returns>
        Task<ResultArgs> GetGroupMembersAsync(int groupId);

        /// <summary>
        /// Returns the offered items (active, not deleted) of a fund-raising event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Kind Gifts table of a gift.
        /// Request Flow: InHandController.GetEventItems() -> IInHandService.GetEventItemsAsync() -> IEventRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A deleted, non-fund-raising or another organisation's event is NotFound.
        /// Repository Interaction: Calls IEventRepository.GetByIdAsync() (usp_Event_Manage 4).
        /// Response Details: ResultArgs with the items, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the items.</returns>
        Task<ResultArgs> GetEventItemsAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an in-hand donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the In Hand form.
        /// Request Flow: InHandController.Create() -> IInHandService.CreateAsync() -> IInHandRepository.CreateAsync().
        /// Validation Details: InHandCreateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer; a failure is never reported as saved (defect 3).
        /// Repository Interaction: Calls IInHandRepository.CreateAsync().
        /// Response Details: ResultArgs with Created, Success (existing donor), NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(InHandCreateDTO input);

        #endregion POST Methods
    }
}
