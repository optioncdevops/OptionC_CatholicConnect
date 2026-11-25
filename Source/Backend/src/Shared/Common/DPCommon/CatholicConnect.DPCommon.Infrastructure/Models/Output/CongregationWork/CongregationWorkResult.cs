namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationWork
{
    /// <summary>
    /// The columns every work output shows: the work, its presence, type, parish and parish institution, the city, the dates, the active flag and the head.
    /// </summary>
    public class CongregationWorkBaseResult
    {
        /// <summary>Gets or sets the work identifier (dbo.CongregationWork.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the work.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the work name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the work type.</summary>
        public int WorkTypeId { get; set; }

        /// <summary>Gets or sets the name of the work type.</summary>
        public string WorkTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the work is located in, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish name, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the parish institution the work is, or null.</summary>
        public int? ParishInstitutionId { get; set; }

        /// <summary>Gets or sets the parish institution name, or null.</summary>
        public string? ParishInstitutionName { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the start date, or null.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the end date, or null.</summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the work is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the head ("First Last": the member of the latest current kind 2 assignment with the role Principal or Administrator), or null.</summary>
        public string? HeadName { get; set; }
    }

    /// <summary>
    /// One row of the Works tab (result 1 of dbo.usp_CongregationWork_Manage ActionId 5), its own row type next to the detail (backend Dapper pitfall).
    /// </summary>
    public class CongregationWorkListResult: CongregationWorkBaseResult
    {
    }

    /// <summary>
    /// One work with every field of the edit dialog (dbo.usp_CongregationWork_Manage ActionId 4).
    /// </summary>
    public class CongregationWorkDetailResult: CongregationWorkBaseResult
    {
        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the country name, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the phone number, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the e-mail address, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The work options (dbo.usp_CongregationWork_Manage ActionId 6): the active work types, and the active works of every congregation in the diocese (Detail: the
    /// congregation's abbreviation, else its name).
    /// </summary>
    public class CongregationWorkOptionsResult
    {
        /// <summary>Gets or sets the active work types.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> WorkTypes { get; set; } = [];

        /// <summary>Gets or sets the active works of the diocese matching the search (at most CongregationLimits.WorkOptionsMaxRows).</summary>
        public IReadOnlyList<CongregationAssignmentTargetResult> Works { get; set; } = [];
    }
}
