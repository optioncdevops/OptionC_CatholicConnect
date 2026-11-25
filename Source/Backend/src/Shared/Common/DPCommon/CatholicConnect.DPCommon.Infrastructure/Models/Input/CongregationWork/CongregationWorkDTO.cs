namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationWork
{
    /// <summary>
    /// The fields of the work form of the Works tab (Congregation Details of a Religious Men or Women Congregations page): name, type, parish, parish institution, dates,
    /// address, contact, website, notes and the active flag. Shared by the add and the edit DTO.
    /// </summary>
    public class CongregationWorkFieldsDTO
    {
        /// <summary>Gets or sets the work name; required, unique among the live works of the presence.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the work type (dbo.CongregationWorkType.Id).</summary>
        public int WorkTypeId { get; set; }

        /// <summary>Gets or sets the parish the work is located in (a parish of the diocese), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish institution the work is (Parish.Institution.Id of a parish of the diocese), or null.</summary>
        public int? ParishInstitutionId { get; set; }

        /// <summary>Gets or sets the date the work started, or null.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the date the work ended, or null; not before the start date.</summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the phone number, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the e-mail address, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the website (http or https), or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the work is active.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO of the Add Work dialog: the presence the work belongs to and its fields. Bound from the JSON body of {Men|Women}CongregationWorkController.SaveWork.
    /// </summary>
    public class CongregationWorkDTO: CongregationWorkFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Edit Work dialog: the work and its fields (the presence of a work never changes). Bound from the JSON body of
    /// {Men|Women}CongregationWorkController.UpdateWork.
    /// </summary>
    public class CongregationWorkUpdateDTO: CongregationWorkFieldsDTO
    {
        /// <summary>Gets or sets the work identifier (dbo.CongregationWork.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the Works tab: the presence, the shared paging, search (prefix of the name) and sort (name, type, parish, city, startedOn, active), and the optional active
    /// and work type filters. Bound from the query string of {Men|Women}CongregationWorkController.GetWorks.
    /// </summary>
    public class CongregationWorkQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose works are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }

        /// <summary>Gets or sets the work type filter, or null for every type.</summary>
        public int? WorkTypeId { get; set; }
    }

    /// <summary>
    /// Query of the work options: the prefix of the work name among the works of every congregation in the diocese. Bound from the query string of
    /// {Men|Women}CongregationWorkController.GetWorkOptions.
    /// </summary>
    public class CongregationWorkOptionsQueryDTO
    {
        /// <summary>Gets or sets the prefix of the work name, or null for the first works by name.</summary>
        public string? Search { get; set; }
    }
}
