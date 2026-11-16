namespace CatholicConnect.Parish.Infrastructure.Models.Input.Import
{
    /// <summary>
    /// The upload of an import (staff or families and members): the filled template. Bound from the multipart form of StaffImportController.UploadStaffFile and
    /// FamilyImportController.UploadFamilyFile. The file is read in memory and never stored.
    /// </summary>
    public class ImportFileDTO
    {
        /// <summary>Gets or sets the filled template (.xlsx, at most 5 MB).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Query of the pending rows of an import: the shared paging, the search (prefix of a name, the sign-in e-mail or the family ref), the sort (rowNo only) and
    /// the filter on errors. Bound from the query string of the row actions of StaffImportController and FamilyImportController.
    /// </summary>
    public class ImportRowQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the filter: null every row, true the rows with an error, false the rows without.</summary>
        public bool? HasErrors { get; set; }
    }

    /// <summary>
    /// The confirm of an import: the pending upload the user reviewed (the summary's BatchId). A newer upload of the same parish is never confirmed in its place.
    /// Bound from the JSON body of StaffImportController.ConfirmStaffImport and FamilyImportController.ConfirmFamilyImport.
    /// </summary>
    public class ImportConfirmDTO
    {
        /// <summary>Gets or sets the pending upload (Parish.ImportBatch.Id).</summary>
        public int BatchId { get; set; }
    }

    /// <summary>
    /// One row of an uploaded sheet as the import procedures receive it: the sheet row number (the number the user finds the row by).
    /// </summary>
    public class ImportRowDTO
    {
        /// <summary>Gets or sets the row number in the sheet (the first data row is 2).</summary>
        public int RowNo { get; set; }
    }

    /// <summary>
    /// The person columns a staff row and a member row share, every cell as the text typed (ConversionHelper.ToCellText); the procedure checks and resolves them.
    /// </summary>
    public class ImportPersonRowDTO: ImportRowDTO
    {
        /// <summary>Gets or sets the code (read only when the parish types its codes).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the prefix (a name of dbo.Prefix).</summary>
        public string? Prefix { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the gender ("Male" or "Female").</summary>
        public string? Gender { get; set; }

        /// <summary>Gets or sets the date of birth (yyyy-MM-dd).</summary>
        public string? DateOfBirth { get; set; }

        /// <summary>Gets or sets the blood group (a name or code of dbo.BloodGroup).</summary>
        public string? BloodGroup { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the contact e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the sign-in e-mail.</summary>
        public string? LoginEmail { get; set; }

        /// <summary>Gets or sets the password as typed (spaces kept); the procedure encrypts it and it is never read back.</summary>
        public string? Password { get; set; }
    }
}
