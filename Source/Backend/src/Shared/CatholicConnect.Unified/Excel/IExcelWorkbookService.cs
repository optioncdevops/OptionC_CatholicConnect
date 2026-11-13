namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// The one place where the company Excel package (BSoft.XlsxForge, decision D11) is used: a feature builds a template or reads an upload through this contract and never calls the library directly.
    /// Everything happens in memory; no file is written.
    /// </summary>
    public interface IExcelWorkbookService
    {
        /// <summary>
        /// Builds an .xlsx workbook from worksheet descriptions.
        /// </summary>
        /// <remarks>
        /// Purpose: Generate a template (headers, an instruction sheet, a date format) for a download.
        /// Request Flow: Feature service -> IExcelWorkbookService.CreateWorkbook() -> BSoft.XlsxForge.
        /// Validation Details: At least one worksheet is required.
        /// Business Logic: The first description becomes the first worksheet; each next one is added in order; text, bold header, date format and column widths are applied as described.
        /// Response Details: The bytes of the workbook (a zip package, it starts with PK).
        /// </remarks>
        /// <param name="sheets">The worksheets to write, in order.</param>
        /// <returns>The bytes of the workbook.</returns>
        /// <exception cref="ArgumentException">Thrown when no worksheet is given.</exception>
        byte[] CreateWorkbook(IReadOnlyList<ExcelSheetData> sheets);

        /// <summary>
        /// Reads the first worksheet of an .xlsx workbook as text.
        /// </summary>
        /// <remarks>
        /// Purpose: Read an uploaded workbook for validation or import.
        /// Request Flow: Feature service -> IExcelWorkbookService.ReadFirstSheet() -> BSoft.XlsxForge.
        /// Validation Details: The stream must be a seekable .xlsx package; a stream that is not one raises InvalidDataException.
        /// Business Logic: Reads from row 1 to the last used row, at most maxRows rows, and from column 1 to the last used column, at most maxColumns columns. A date cell (any date or time number format) becomes yyyy-MM-dd, a number its invariant text, a logical value True or False, a text stays as it is; an empty cell is null.
        /// Response Details: The rows read and whether the worksheet has more rows than the limit.
        /// </remarks>
        /// <param name="stream">A seekable stream holding the workbook.</param>
        /// <param name="maxRows">The most rows to read.</param>
        /// <param name="maxColumns">The most columns to read.</param>
        /// <returns>The content of the first worksheet.</returns>
        /// <exception cref="InvalidDataException">Thrown when the stream is not a readable .xlsx workbook.</exception>
        ExcelSheetContent ReadFirstSheet(Stream stream, int maxRows, int maxColumns);
    }
}
