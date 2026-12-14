namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of a staff content change (the Result column): a save gives the id (add or change), the number of hours added or 0 / -1 for a miss; a delete gives 1 or 0.
    /// </summary>
    public class ContentSaveResult
    {
        /// <summary>Gets or sets the outcome value.</summary>
        public int Result { get; set; }
    }
}
