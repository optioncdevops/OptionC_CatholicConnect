namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The private intention of a member for a candle. The parish and the user are the token's.
    /// </summary>
    public class CandleDTO
    {
        /// <summary>Gets or sets the private intention (optional).</summary>
        public string Intention { get; set; } = string.Empty;
    }
}
