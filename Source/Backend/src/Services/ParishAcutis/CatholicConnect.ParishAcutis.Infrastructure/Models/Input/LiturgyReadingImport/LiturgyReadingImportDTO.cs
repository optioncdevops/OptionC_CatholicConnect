namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.LiturgyReadingImport
{
    /// <summary>
    /// Input DTO of the import validate and commit actions: the uploaded Excel workbook (multipart form field "file"). Never a user id or an audit value.
    /// </summary>
    public class LiturgyReadingImportDTO
    {
        /// <summary>
        /// Gets or sets the uploaded .xlsx workbook (the first worksheet holds the readings).
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One data row of an import file once its cells were read and converted: the nine reading columns of <see cref="LiturgyReadingDTO"/> and the worksheet row they came from.
    /// </summary>
    public class LiturgyReadingImportRowDTO: LiturgyReadingDTO
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the first data row is 2), the key of the row in the table-valued parameter and in the answer.
        /// </summary>
        public int RowNumber { get; set; }
    }
}
