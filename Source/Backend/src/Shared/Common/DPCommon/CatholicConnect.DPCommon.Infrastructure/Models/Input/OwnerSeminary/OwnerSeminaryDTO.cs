namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.OwnerSeminary
{
    /// <summary>
    /// The seminary fields of the Add and Edit Seminary forms (Diocese Portal and Congregation Portal > Seminaries). The owner is never a field: it comes from the caller's token.
    /// </summary>
    public class OwnerSeminaryBaseDTO
    {
        /// <summary>Gets or sets the seminary name (unique among active seminaries).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public int SeminaryType { get; set; }

        /// <summary>Gets or sets the stages offered: one or more of 1 Propaedeutic to 4 Vocational Synthesis, or only 5 (Minor Seminary pathway) for a Minor Seminary.</summary>
        public List<int> StageIds { get; set; } = [];

        /// <summary>Gets or sets the diocese where the seminary stands (defaults to the owner diocese on the form).</summary>
        public int LocatedInDioceseId { get; set; }

        /// <summary>Gets or sets the date the seminary was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city (required).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the county, or null.</summary>
        public string? County { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the ZIP code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (required).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the phone, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the fax, or null.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets the seminary e-mail (required).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }
    }

    /// <summary>
    /// The Add Seminary form: the seminary and its first Administrator (URD 7.1: Admin Account required on create).
    /// </summary>
    public class OwnerSeminaryDTO: OwnerSeminaryBaseDTO
    {
        /// <summary>Gets or sets the Administrator's first name.</summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Administrator's last name.</summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Administrator's sign-in e-mail (unique among Seminary accounts).</summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the Administrator's mobile number, or null.</summary>
        public string? AdminMobile { get; set; }

        /// <summary>Gets or sets the Administrator's first password; encrypted in SQL Server, never stored in clear, logged or returned.</summary>
        public string AdminPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Edit Seminary form: the seminary to change and its fields (the owner, the Administrator and the status are not changed here).
    /// </summary>
    public class OwnerSeminaryUpdateDTO: OwnerSeminaryBaseDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Activates or deactivates a seminary (a seminary is never deleted).
    /// </summary>
    public class OwnerSeminaryStatusDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the seminary is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The list query of the Seminaries page: paging, search on name and city, and the sort column (Name, Type, City, Seminarians, Status).
    /// </summary>
    public class OwnerSeminaryQueryDTO: PagedQueryDTO
    {
    }
}
