namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of lighting a candle (the Result column).
    /// </summary>
    public class CandleSaveResult
    {
        /// <summary>Gets or sets the outcome code (see <see cref="CandleOutcome"/>).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The values of the Result column of the candle procedure.
    /// </summary>
    public enum CandleOutcome
    {
        /// <summary>The caller already has a candle burning.</summary>
        Blocked = -1,

        /// <summary>Not used by the procedure; keeps the zero value of the enum defined.</summary>
        None = 0,

        /// <summary>The candle was lit.</summary>
        Lit = 1
    }
}
