namespace CatholicConnect.Diocese.Infrastructure.Models.Input.VicariateImport
{
    /// <summary>
    /// Input DTO of the Import Vicariate calls: the one Excel workbook (.xlsx, at most 2 MB). Bound from the multipart form of VicariateImportController.ValidateVicariateImport and
    /// CommitVicariateImport (field name File). The diocese and the user are never part of the request.
    /// </summary>
    public class VicariateImportDTO
    {
        /// <summary>
        /// Gets or sets the uploaded workbook.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One data row of the workbook after it was read: the values the repository passes to Diocese.usp_VicariateImport_Manage as JSON. The property names are the JSON names the
    /// procedure reads.
    /// </summary>
    public class VicariateImportRowDTO
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the first data row is 2), used to report errors.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the vicariate id typed in the file, or null when empty; ignored by the procedure when the diocese generates its ids.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the vicariate name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the vicar general (dbo.UserDetails.Id).
        /// </summary>
        public int VicarId { get; set; }

        /// <summary>
        /// Gets or sets the start date (the establishment date when the file leaves it empty).
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the mobile number in the format (999) 999-9999.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail of the vicariate.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the notes, or null when empty.
        /// </summary>
        public string? Notes { get; set; }
    }
}
