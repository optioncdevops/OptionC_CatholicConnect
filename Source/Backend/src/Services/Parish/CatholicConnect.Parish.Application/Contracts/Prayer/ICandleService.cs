namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the votive candle of the Parish microservice (Prayer page, feature 131). The parish and the user are the token's.
    /// </summary>
    public interface ICandleService
    {
        #region POST Methods

        /// <summary>
        /// Lights a candle.
        /// </summary>
        /// <param name="input">The private intention.</param>
        /// <returns>A ResultArgs with 201 or 409.</returns>
        Task<ResultArgs> LightAsync(CandleDTO input);

        #endregion POST Methods
    }
}
