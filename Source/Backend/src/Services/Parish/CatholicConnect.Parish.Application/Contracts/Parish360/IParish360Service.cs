namespace CatholicConnect.Parish.Application.Contracts.Parish360
{
    /// <summary>
    /// Business logic of the Parish 360 View of the Parish microservice (menu "Parish 360 View", feature 111, owner decision O5); every method returns a
    /// ResultArgs with an explicit status and a catalog message.
    /// </summary>
    public interface IParish360Service
    {
        /// <summary>Returns the 360 View of the signed-in user's parish: the counts for every caller, the names only of the sections the role may read.</summary>
        /// <returns>ResultArgs containing a Parish360Result.</returns>
        Task<ResultArgs> GetParish360Async();
    }
}
