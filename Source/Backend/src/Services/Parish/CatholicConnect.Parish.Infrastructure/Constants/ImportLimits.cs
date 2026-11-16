namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the two Excel imports (phase 4 step D, decision P26): the uploaded file and the number of rows one upload may stage. The row limits keep a
    /// pending upload small (the plan check of script 075 measured a hundred times more rows) and are also the rows of the templates that get the drop-down
    /// lists. The validator and the service are authoritative; the frontend mirrors these values.
    /// </summary>
    public static class ImportLimits
    {
        /// <summary>The largest upload in bytes (5 MB).</summary>
        public const int FileMaxBytes = 5_242_880;

        /// <summary>The longest file name kept with the pending upload (Parish.ImportBatch.FileName nvarchar(255)).</summary>
        public const int FileNameMaxLength = 255;

        /// <summary>The extension of an Excel workbook, the only kind of file accepted.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The first bytes of a zip package (an .xlsx workbook is one): "PK", 3, 4.</summary>
        public static ReadOnlySpan<byte> ZipSignature => [0x50, 0x4B, 0x03, 0x04];

        /// <summary>The number of signature bytes read from an upload.</summary>
        public const int SignatureLength = 4;

        /// <summary>The most staff rows one upload stages.</summary>
        public const int StaffMaxRows = 1_000;

        /// <summary>The most family rows one upload stages.</summary>
        public const int FamilyMaxRows = 2_000;

        /// <summary>The most member rows one upload stages.</summary>
        public const int MemberMaxRows = 10_000;

        /// <summary>The most rows a register import (baptism, eucharist, confirmation, matrimony) accepts in one upload.</summary>
        public const int SacramentMaxRows = 2_000;

        /// <summary>The kind of a staff upload (Parish.ImportBatch.Kind).</summary>
        public const byte StaffKind = 1;

        /// <summary>The kind of a families and members upload (Parish.ImportBatch.Kind).</summary>
        public const byte FamilyKind = 2;
    }
}
