namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationParish
{
    /// <summary>
    /// A parish of the diocese for the parish search (dbo.usp_CongregationParish_Manage ActionId 6): the identifier, the name and the city.
    /// </summary>
    public class CongregationParishOptionResult
    {
        /// <summary>Gets or sets the parish identifier (dbo.Parish.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish, or null.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// One row of the Parishes tab with every column the edit dialog needs (result 1 of dbo.usp_CongregationParish_Manage ActionId 5).
    /// </summary>
    public class CongregationParishListResult
    {
        /// <summary>Gets or sets the link identifier (dbo.CongregationParish.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the link.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the parish, or null.</summary>
        public string? ParishCity { get; set; }

        /// <summary>Gets or sets the link kind: 1 Serves In, 2 Entrusted.</summary>
        public byte LinkKind { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>Gets or sets the last day of the agreement, or null.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the end date, or null for a current link.</summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }
}
