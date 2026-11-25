namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CongregationProvince
{
    /// <summary>
    /// The editable columns every province save sends (add and update), as the JSON body of the province form. The audit columns are never part of it; the
    /// congregation of a province is chosen on the add and never changes.
    /// </summary>
    public class CongregationProvinceBaseDTO
    {
        /// <summary>
        /// Gets or sets the province name (unique per congregation among the live provinces).
        /// </summary>
        public string Name { get; set; } = string.Empty;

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
        /// Gets or sets the state (dbo.State.Id, of the country), or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id), or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the name of the provincial superior, or null.
        /// </summary>
        public string? ProvincialSuperior { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the province, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the province, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the website address (http or https), or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the province is active (offered to the dioceses).
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add a province to a congregation. Bound from the JSON body of CongregationProvinceController.SaveProvince.
    /// </summary>
    public class CongregationProvinceDTO: CongregationProvinceBaseDTO
    {
        /// <summary>
        /// Gets or sets the congregation the province belongs to.
        /// </summary>
        public int CongregationId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a province: the editable columns plus the identifier. Bound from the JSON body of CongregationProvinceController.UpdateProvince.
    /// </summary>
    public class CongregationProvinceUpdateDTO: CongregationProvinceBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the province to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the provinces of one congregation: the congregation plus paging, search (name prefix) and sort (name, city, provincialSuperior, isActive).
    /// Bound from the query string of CongregationProvinceController.GetProvinces.
    /// </summary>
    public class CongregationProvinceQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the congregation whose provinces are listed.
        /// </summary>
        public int CongregationId { get; set; }
    }
}
