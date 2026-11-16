namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the schedule items of the worship services (Parish.usp_WorshipServiceItem_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IWorshipServiceItemRepository
    {
        /// <summary>Reads the items of a service by order number.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items.</returns>
        Task<List<WorshipServiceItemListResult>> GetListAsync(int serviceId);

        /// <summary>Reads one item with its song ids.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        Task<WorshipServiceItemResult?> GetByIdAsync(int id);

        /// <summary>Reads the lists of the item form.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The teams of the service and the songs of the parish.</returns>
        Task<WorshipServiceItemOptionsResult> GetOptionsAsync(int serviceId);

        /// <summary>Adds an item with its songs.</summary>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceItemDTO input);

        /// <summary>Updates an item and replaces its songs.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceItemUpdateDTO input);

        /// <summary>Deletes (soft delete) an item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> DeleteAsync(int id);
    }
}
