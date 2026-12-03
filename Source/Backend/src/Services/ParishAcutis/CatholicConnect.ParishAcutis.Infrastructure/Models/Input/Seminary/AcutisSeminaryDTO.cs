namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Seminary
{
    /// <summary>
    /// The owner of a seminary as the Acutis forms send it (Add Seminary and Transfer Ownership): the owner type and the diocese, or the congregation with an optional province.
    /// The Add form and the Transfer form share these fields but no other base, so both implement this contract and AcutisSeminaryOwnerDTOValidator checks it once.
    /// </summary>
    public interface IAcutisSeminaryOwner
    {
        /// <summary>Gets or sets the owner type: 1 Diocese, 2 Congregation.</summary>
        byte OwnerType { get; set; }

        /// <summary>Gets or sets the owning diocese (required when the owner type is 1).</summary>
        int? OwnerDioceseId { get; set; }

        /// <summary>Gets or sets the owning congregation (required when the owner type is 2).</summary>
        int? OwnerCongregationId { get; set; }

        /// <summary>Gets or sets the province of the owning congregation, or null.</summary>
        int? OwnerProvinceId { get; set; }
    }

    /// <summary>
    /// The seminary fields of the Acutis Add and Edit Seminary forms (the same fields as the owner-side OwnerSeminaryBaseDTO of the Diocese and Congregation portals).
    /// </summary>
    public class AcutisSeminaryBaseDTO
    {
        /// <summary>Gets or sets the seminary name (unique among active seminaries).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public int SeminaryType { get; set; }

        /// <summary>Gets or sets the stages offered: one or more of 1 Propaedeutic to 4 Vocational Synthesis, or only 5 (Minor Seminary pathway) for a Minor Seminary.</summary>
        public List<int> StageIds { get; set; } = [];

        /// <summary>Gets or sets the diocese where the seminary stands.</summary>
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
    /// The Acutis Add Seminary form: the owner chosen on the form, the seminary and its first Administrator (URD 7.1: Admin Account required on create).
    /// </summary>
    public class AcutisSeminaryDTO: AcutisSeminaryBaseDTO, IAcutisSeminaryOwner
    {
        /// <summary>Gets or sets the owner type: 1 Diocese, 2 Congregation.</summary>
        public byte OwnerType { get; set; }

        /// <summary>Gets or sets the owning diocese (required when the owner type is 1).</summary>
        public int? OwnerDioceseId { get; set; }

        /// <summary>Gets or sets the owning congregation (required when the owner type is 2).</summary>
        public int? OwnerCongregationId { get; set; }

        /// <summary>Gets or sets the province of the owning congregation, or null.</summary>
        public int? OwnerProvinceId { get; set; }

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
    /// The Acutis Edit Seminary form: the seminary to change and its fields (the owner, the Administrator and the status are not changed here).
    /// </summary>
    public class AcutisSeminaryUpdateDTO: AcutisSeminaryBaseDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Activates or deactivates a seminary (a seminary is never deleted: URD 7.1).
    /// </summary>
    public class AcutisSeminaryStatusDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the seminary is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The owner fields as a class, the base of the Transfer Ownership form.
    /// </summary>
    public class AcutisSeminaryOwnerDTO: IAcutisSeminaryOwner
    {
        /// <summary>Gets or sets the new owner type: 1 Diocese, 2 Congregation.</summary>
        public byte OwnerType { get; set; }

        /// <summary>Gets or sets the new owning diocese (required when the owner type is 1).</summary>
        public int? OwnerDioceseId { get; set; }

        /// <summary>Gets or sets the new owning congregation (required when the owner type is 2).</summary>
        public int? OwnerCongregationId { get; set; }

        /// <summary>Gets or sets the province of the new owning congregation, or null.</summary>
        public int? OwnerProvinceId { get; set; }
    }

    /// <summary>
    /// The Transfer Ownership form: the seminary, its new owner, the reason and the date the transfer takes effect (kept in Seminary.OwnershipTransfer).
    /// </summary>
    public class AcutisSeminaryTransferDTO: AcutisSeminaryOwnerDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the reason of the transfer (required, at most 500 characters).</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the transfer takes effect (required).</summary>
        public DateTime? EffectiveDate { get; set; }
    }

    /// <summary>
    /// The list query of the Acutis Seminaries page: paging, search on name, city and owner name, the sort column (Name, Type, OwnerType, Owner, City, Diocese, Seminarians,
    /// Status) and the owner type and status filters.
    /// </summary>
    public class AcutisSeminaryQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the owner type filter: 1 Diocese, 2 Congregation, or null for every owner.</summary>
        public byte? OwnerType { get; set; }

        /// <summary>Gets or sets the status filter: true active, false inactive, or null for both.</summary>
        public bool? IsActive { get; set; }
    }
}
