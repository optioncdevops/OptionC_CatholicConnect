namespace CatholicConnect.Parish.Infrastructure.Interfaces.DocumentLibrary
{
    /// <summary>
    /// The one place that reads and fills the AcroForm fields of a PDF file (phase DC3, personalised pre-filled PDFs). Everything happens in memory: the
    /// file is never written back to the file folder. Implemented with PDFsharp (MIT) by PdfFormFiller.
    /// </summary>
    public interface IPdfFormFiller
    {
        /// <summary>
        /// Reads the terminal fields of the PDF's form (the fields that hold a value; their full names join the partial names of the parents with dots).
        /// </summary>
        /// <param name="pdf">The PDF file.</param>
        /// <returns>The fields in document order, or an empty list when the PDF has no form. Throws when the bytes are not a readable PDF.</returns>
        IReadOnlyList<PdfFormFieldResult> ReadFields(byte[] pdf);

        /// <summary>
        /// Writes the given values into the text fields of the same full names, marks those fields read-only, asks the viewer to redraw the fields
        /// (/NeedAppearances) and returns the new file. A name that is not a text field of the PDF is ignored; the other fields are left as they are.
        /// </summary>
        /// <param name="pdf">The PDF file.</param>
        /// <param name="values">The values by full field name.</param>
        /// <returns>The filled PDF file.</returns>
        byte[] Fill(byte[] pdf, IReadOnlyDictionary<string, string> values);
    }
}
