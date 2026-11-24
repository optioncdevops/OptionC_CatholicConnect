namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CongregationProvince
{
    /// <summary>
    /// The columns every province output shows: the identifier, the congregation and the name.
    /// </summary>
    public class CongregationProvinceBaseResult
    {
        /// <summary>
        /// Gets or sets the province identifier (dbo.CongregationProvince.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the congregation the province belongs to.
        /// </summary>
        public int CongregationId { get; set; }

        /// <summary>
        /// Gets or sets the province name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the province list of a congregation. Mapped by Dapper from result 1 of dbo.usp_CongregationProvince_Manage (ActionId 5).
    /// </summary>
    public class CongregationProvinceListResult: CongregationProvinceBaseResult
    {
        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the country name, or null.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets the provincial superior, or null.
        /// </summary>
        public string? ProvincialSuperior { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the province is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a diocese uses the province, so a delete is refused.
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One province with every column of the form and the congregation name. Mapped by Dapper from dbo.usp_CongregationProvince_Manage (ActionId 4).
    /// </summary>
    public class CongregationProvinceResult: CongregationProvinceBaseResult
    {
        /// <summary>
        /// Gets or sets the congregation name.
        /// </summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state identifier, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country identifier, or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the provincial superior, or null.
        /// </summary>
        public string? ProvincialSuperior { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the website address, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the province is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of dbo.usp_CongregationProvince_Manage (an add returns the new id when positive).
    /// </summary>
    public enum CongregationProvinceSaveStatus
    {
        /// <summary>A province of the congregation has the same name.</summary>
        NameExists = -99,

        /// <summary>The state does not belong to the country.</summary>
        InvalidState = -98,

        /// <summary>The country does not exist or is not active.</summary>
        InvalidCountry = -97,

        /// <summary>The congregation does not exist.</summary>
        CongregationNotFound = -95,

        /// <summary>A diocese or an active portal account uses the province (script 481).</summary>
        InUse = -4,

        /// <summary>The province does not exist.</summary>
        NotFound = 0,

        /// <summary>The province was updated or deleted.</summary>
        Done = 1
    }
}
