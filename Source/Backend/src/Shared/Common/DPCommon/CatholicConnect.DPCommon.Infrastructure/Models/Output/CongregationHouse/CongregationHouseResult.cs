namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationHouse
{
    /// <summary>
    /// The columns every house output shows: the house, its presence, type and parish, the city, the dates and the active flag.
    /// </summary>
    public class CongregationHouseBaseResult
    {
        /// <summary>Gets or sets the house identifier (dbo.CongregationHouse.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the house.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the house name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the house type.</summary>
        public int HouseTypeId { get; set; }

        /// <summary>Gets or sets the name of the house type.</summary>
        public string HouseTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the house lies in, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish name, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the establishment date, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the closing date, or null.</summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the house is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the Houses tab (result 1 of dbo.usp_CongregationHouse_Manage ActionId 5), its own row type next to the detail (backend Dapper pitfall), with the Local
    /// Superior and Residents columns of the assignments (version 2 of the procedure, script 304).
    /// </summary>
    public class CongregationHouseListResult: CongregationHouseBaseResult
    {
        /// <summary>Gets or sets the member of the current Residence assignment with the role Local Superior ("First Last"), or null.</summary>
        public string? LocalSuperiorName { get; set; }

        /// <summary>Gets or sets the number of current residents (open Residence assignments of live members).</summary>
        public int ResidentCount { get; set; }
    }

    /// <summary>
    /// One house with every field of the edit dialog (dbo.usp_CongregationHouse_Manage ActionId 4).
    /// </summary>
    public class CongregationHouseDetailResult: CongregationHouseBaseResult
    {
        /// <summary>Gets or sets the date of the bishop's consent, or null.</summary>
        public DateTime? BishopConsentOn { get; set; }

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

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The selects of the house and document forms (dbo.usp_CongregationHouse_Manage ActionId 6): the active house types, and the active houses of the presence.
    /// </summary>
    public class CongregationHouseOptionsResult
    {
        /// <summary>Gets or sets the active house types.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> HouseTypes { get; set; } = [];

        /// <summary>Gets or sets the active houses of the presence (none for a presence of another diocese or type).</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Houses { get; set; } = [];
    }
}
