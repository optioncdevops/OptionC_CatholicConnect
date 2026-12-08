namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Resume
{
    /// <summary>
    /// Input DTO of ResumeController.UploadResume (phase JP3, D3-7), multipart fields "file" and "name". The name is optional: without it the upload's file name
    /// without the path and the extension is the display name.
    /// </summary>
    public class ResumeUploadDTO
    {
        /// <summary>
        /// Gets or sets the uploaded file (PDF, DOC or DOCX, at most ResumeLimits.MaxBytes; the type is checked by the extension and the first bytes).
        /// </summary>
        public IFormFile? File { get; set; }

        /// <summary>
        /// Gets or sets the display name (1 to ResumeLimits.NameMaxLength), or null to use the upload's file name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Returns the display name the résumé gets: the sent name trimmed, or the upload's file name without the path and the extension.
        /// </summary>
        /// <returns>The display name, or an empty text when neither gives one.</returns>
        public string DisplayName()
        {
            return string.IsNullOrWhiteSpace(Name) ? Path.GetFileNameWithoutExtension(File?.FileName ?? string.Empty).Trim() : Name.Trim();
        }

        /// <summary>
        /// Recognises the file type by the extension and the content together: a PDF starts with "%PDF-"; a DOC starts with the OLE header and holds the Word
        /// stream (IsWordBinary); a DOCX starts with a zip header and is a Word package (IsWordPackage). A file whose content does not match its extension, such as
        /// any zip or OLE file renamed, is not recognised.
        /// </summary>
        /// <returns>The stored type ("pdf", "doc" or "docx"), or null.</returns>
        public string? FileTypeByContent()
        {
            if (File is null || File.Length == 0)
            {
                return null;
            }

            Span<byte> header = stackalloc byte[ResumeLimits.SignatureLength];
            using var stream = File.OpenReadStream();
            int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
            ReadOnlySpan<byte> bytes = header[..read];
            string extension = Path.GetExtension(File.FileName).TrimStart('.').ToLowerInvariant();
            return extension switch
            {
                ResumeLimits.PdfType when bytes.StartsWith(UploadLimits.PdfSignature) => ResumeLimits.PdfType,
                ResumeLimits.DocType when bytes.StartsWith(ResumeLimits.OleSignature) && IsWordBinary() => ResumeLimits.DocType,
                ResumeLimits.DocxType when bytes.StartsWith(ResumeLimits.ZipSignature) && IsWordPackage() => ResumeLimits.DocxType,
                _ => null
            };
        }

        /// <summary>
        /// Tells whether the upload is a Word package (DOCX): a readable zip with at most ResumeLimits.PackageEntriesMax entries, declaring at most
        /// ResumeLimits.PackageUncompressedMaxBytes in all, that holds "[Content_Types].xml" and "word/document.xml". Nothing is extracted.
        /// </summary>
        /// <returns>True for a Word package; false for any other zip, a damaged or truncated one, or no file.</returns>
        public bool IsWordPackage()
        {
            if (File is null)
            {
                return false;
            }

            try
            {
                using var stream = File.OpenReadStream();
                using var package = new ZipArchive(stream, ZipArchiveMode.Read);
                if (package.Entries.Count > ResumeLimits.PackageEntriesMax || package.Entries.Sum(entry => entry.Length) > ResumeLimits.PackageUncompressedMaxBytes)
                {
                    return false;
                }

                return package.Entries.Any(entry => entry.FullName == ResumeLimits.PackageContentTypesEntry) && package.Entries.Any(entry => entry.FullName == ResumeLimits.PackageDocumentEntry);
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Tells whether the upload is a Word binary document (DOC): its compound file directory names the "WordDocument" stream (the name as UTF-16, as the
        /// directory stores it). An Excel, installer or other OLE file renamed .doc has no such stream.
        /// </summary>
        /// <returns>True for a Word binary document; false otherwise.</returns>
        public bool IsWordBinary()
        {
            if (File is null)
            {
                return false;
            }

            using var stream = File.OpenReadStream();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.GetBuffer().AsSpan(0, (int)copy.Length).IndexOf(ResumeLimits.WordDocumentStreamName) >= 0;
        }
    }

    /// <summary>
    /// Input DTO of ResumeController.RenameResume: the résumé and its new display name.
    /// </summary>
    public class ResumeRenameDTO
    {
        /// <summary>
        /// Gets or sets the résumé id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the new display name (1 to ResumeLimits.NameMaxLength).
        /// </summary>
        public string? Name { get; set; }
    }

    /// <summary>
    /// The row the service records after it stored a résumé file (usp_Resume_Manage 1); built by the service, never bound from a request.
    /// </summary>
    public class ResumeRecordDTO
    {
        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the server-chosen stored file name.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored type ("pdf", "doc" or "docx").
        /// </summary>
        public string FileType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size of the file in bytes.
        /// </summary>
        public long SizeBytes { get; set; }
    }
}
