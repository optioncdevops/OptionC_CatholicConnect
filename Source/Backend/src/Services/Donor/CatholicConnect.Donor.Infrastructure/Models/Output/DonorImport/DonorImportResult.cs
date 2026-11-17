namespace CatholicConnect.Donor.Infrastructure.Models.Output.DonorImport
{
    /// <summary>
    /// The status of one e-mail of an import (Donor.usp_DonorImport_Manage ActionId 1): 1 New, 2 Member, 3 Existing, 4 Deleted, 5 Unavailable.
    /// </summary>
    public class DonorImportEmailStatusResult
    {
        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the status code (the Application enum DonorImportEmailStatus).</summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One row of the preview: the 19 columns as text (normalised when they could be read: dates MM/dd/yyyy, gender M / F / O, numbers as
    /// digits, state in upper case; as typed otherwise), the status of its e-mail and its errors.
    /// </summary>
    public class DonorImportRowResult: DonorImportRowDTO
    {
        /// <summary>Gets or sets the status of the e-mail: New, Member, Existing, Deleted, Unavailable, or empty when the e-mail itself has an error.</summary>
        public string EmailStatus { get; set; } = string.Empty;

        /// <summary>Gets or sets the errors of the row (field = the camelCase name of the column, message = the Title Case text).</summary>
        public List<ErrorDetail> Errors { get; set; } = [];
    }

    /// <summary>
    /// The answer of Validate, and of a Commit refused for row errors: every data row with its errors and the counts.
    /// </summary>
    public class DonorImportValidationResult
    {
        /// <summary>Gets or sets the data rows, in worksheet order (empty rows skipped).</summary>
        public List<DonorImportRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of rows without an error.</summary>
        public int ValidCount { get; set; }

        /// <summary>Gets or sets the number of rows with at least one error.</summary>
        public int ErrorCount { get; set; }
    }

    /// <summary>
    /// The answer of Commit (Donor.usp_DonorImport_Manage ActionId 2).
    /// </summary>
    public class DonorImportCommitResult
    {
        /// <summary>Gets or sets the outcome code (1 done).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the number of new accounts created.</summary>
        public int CreatedCount { get; set; }

        /// <summary>Gets or sets the number of existing accounts that joined the organisation, deleted members restored included.</summary>
        public int JoinedCount { get; set; }

        /// <summary>Gets or sets the number of rows skipped (already members, unavailable accounts, an e-mail repeated in the rows).</summary>
        public int SkippedCount { get; set; }
    }

    /// <summary>
    /// One row of the Revert Last Import list (Donor.usp_DonorImport_Manage ActionId 3).
    /// </summary>
    public class DonorImportRevertItemResult
    {
        /// <summary>Gets or sets the account.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name as "Last, First" (as stored at the import).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of Revert (Donor.usp_DonorImport_Manage ActionId 4).
    /// </summary>
    public class DonorImportRevertResult
    {
        /// <summary>Gets or sets the outcome code (1 done, 2 nothing to revert).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the number of users reverted.</summary>
        public int RevertedCount { get; set; }
    }
}
