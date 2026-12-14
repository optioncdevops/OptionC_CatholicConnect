namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the votive candle of the Parish microservice (Parish.usp_Candle_Manage). The parish and the user are the token's.
    /// </summary>
    public interface ICandleRepository
    {
        #region POST Methods

        /// <summary>
        /// Lights a candle with a private intention.
        /// </summary>
        /// <param name="input">The intention.</param>
        /// <returns>The outcome in Result.</returns>
        Task<CandleSaveResult> LightAsync(CandleDTO input);

        #endregion POST Methods
    }
}
