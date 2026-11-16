namespace CatholicConnect.Diocese.Infrastructure.Models.Input.ParishImport
{
    /// <summary>
    /// Input DTO of the Import Parish calls: the one Excel workbook (.xlsx, at most 2 MB). Bound from the multipart form of ParishImportController.ValidateParishImport and
    /// CommitParishImport (field name File). The diocese and the user are never part of the request.
    /// </summary>
    public class ParishImportDTO
    {
        /// <summary>
        /// Gets or sets the uploaded workbook.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One data row of the workbook after it was read: the values the repository passes to Diocese.usp_ParishImport_Manage as JSON. The property names are the JSON names the
    /// procedure reads. The administrator password lives only in this object and in the call; it is never returned or logged.
    /// </summary>
    public class ParishImportRowDTO
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the first data row is 2), used to report errors.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the parish id typed in the file, or null when empty; ignored by the procedure when the diocese generates its ids.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate (dbo.Vicariate.Id), or null.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the pastor (dbo.UserDetails.Id), or null.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the establishment date (the start date of the parish too).
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2, or null when empty.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail of the parish office.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name of the parish administrator.
        /// </summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the parish administrator.
        /// </summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the login e-mail of the parish administrator.
        /// </summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the parish administrator as typed in the file; the procedure encrypts it.
        /// </summary>
        public string AdminPassword { get; set; } = string.Empty;
    }
}
