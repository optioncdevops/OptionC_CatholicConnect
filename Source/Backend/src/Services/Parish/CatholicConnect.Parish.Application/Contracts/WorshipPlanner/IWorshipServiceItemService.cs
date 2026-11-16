namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the schedule items of the worship services of the signed-in user's parish.
    /// </summary>
    public interface IWorshipServiceItemService
    {
        /// <summary>Returns the items of a service.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the items.</returns>
        Task<ResultArgs> GetItemsAsync(int serviceId);

        /// <summary>Returns one item with its song ids.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        Task<ResultArgs> GetItemAsync(int id);

        /// <summary>Returns the lists of the item form.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the teams of the service and the songs of the parish.</returns>
        Task<ResultArgs> GetOptionsAsync(int serviceId);

        /// <summary>Adds an item.</summary>
        /// <param name="input">The form with the service.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddItemAsync(WorshipServiceItemDTO input);

        /// <summary>Updates an item.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateItemAsync(WorshipServiceItemUpdateDTO input);

        /// <summary>Deletes an item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteItemAsync(int id);
    }
}
