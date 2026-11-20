namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationHouse
{
    /// <summary>
    /// The fields of the house form of the Houses tab (Congregation Details of a Religious Men or Women Congregations page): name, type, parish, dates, address, contact,
    /// notes and the active flag. Shared by the add and the edit DTO.
    /// </summary>
    public class CongregationHouseFieldsDTO
    {
        /// <summary>Gets or sets the house name; required, unique among the live houses of the presence.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the house type (dbo.CongregationHouseType.Id).</summary>
        public int HouseTypeId { get; set; }

        /// <summary>Gets or sets the parish the house lies in (a parish of the diocese), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the date of the bishop's consent to the house (canon 609), or null.</summary>
        public DateTime? BishopConsentOn { get; set; }

        /// <summary>Gets or sets the date the house was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the date the house was closed, or null; not before the establishment date.</summary>
        public DateTime? ClosedOn { get; set; }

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

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the house is active.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO of the Add House dialog: the presence the house belongs to and its fields. Bound from the JSON body of {Men|Women}CongregationHouseController.SaveHouse.
    /// </summary>
    public class CongregationHouseDTO: CongregationHouseFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Edit House dialog: the house and its fields (the presence of a house never changes). Bound from the JSON body of
    /// {Men|Women}CongregationHouseController.UpdateHouse.
    /// </summary>
    public class CongregationHouseUpdateDTO: CongregationHouseFieldsDTO
    {
        /// <summary>Gets or sets the house identifier (dbo.CongregationHouse.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the Houses tab: the presence, the shared paging, search (prefix of the name) and sort (name, type, parish, city, establishedOn, active), and the optional
    /// active filter. Bound from the query string of {Men|Women}CongregationHouseController.GetHouses.
    /// </summary>
    public class CongregationHouseQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose houses are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }
    }
}
