namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the institution register (scripts 619 to 625, Doc/Migration/Institution/README.md). Each value equals the column or parameter size; the validators, the
    /// repository parameter sizes and the import read them; the frontend validator of the diocese app mirrors them.
    /// </summary>
    public static class InstitutionRegisterLimits
    {
        /// <summary>dbo.Institution.Name.</summary>
        public const int NameMaxLength = 200;

        /// <summary>dbo.Institution.Code.</summary>
        public const int CodeMaxLength = 20;

        /// <summary>dbo.Institution.ClosedReason.</summary>
        public const int ClosedReasonMaxLength = 500;

        /// <summary>dbo.InstitutionParish.Notes.</summary>
        public const int NotesMaxLength = 500;

        /// <summary>dbo.InstitutionStaff.FirstName and LastName (the first Admin).</summary>
        public const int PersonNameMaxLength = 100;

        /// <summary>dbo.InstitutionStaff.Email (the first Admin).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The hours added to UTC to get the latest local date of any diocese (a date "today" is never refused as future).</summary>
        public const int LatestUtcOffsetHours = 14;

        /// <summary>The list sort column of the name (the default).</summary>
        public const string SortByName = "name";

        /// <summary>The list sort column of the type.</summary>
        public const string SortByType = "type";

        /// <summary>The list sort column of the owner.</summary>
        public const string SortByOwner = "owner";

        /// <summary>The list sort column of the parish.</summary>
        public const string SortByParish = "parish";

        /// <summary>The list sort column of the established date.</summary>
        public const string SortByEstablishedOn = "establishedOn";

        /// <summary>The list sort column of the status.</summary>
        public const string SortByStatus = "status";
    }

    /// <summary>
    /// Limits and fixed texts of the Institutions import (decision IN28; dbo.usp_InstitutionImport_Manage, script 625).
    /// </summary>
    public static class InstitutionImportLimits
    {
        /// <summary>The largest workbook accepted (2 MB).</summary>
        public const int MaxFileBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows in one file.</summary>
        public const int MaxDataRows = 1000;

        /// <summary>The most worksheet rows read (blank rows included).</summary>
        public const int MaxSheetRows = 5001;

        /// <summary>The most row messages listed in one answer.</summary>
        public const int MaxListedMessages = 200;

        /// <summary>The number of columns of the Institutions worksheet.</summary>
        public const int ColumnCount = 10;

        /// <summary>The only file extension accepted.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of the template.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The file name of the template.</summary>
        public const string TemplateFileName = "InstitutionsTemplate.xlsx";

        /// <summary>The data worksheet.</summary>
        public const string InstitutionsSheetName = "Institutions";

        /// <summary>The worksheet listing the institution types.</summary>
        public const string TypesSheetName = "Type List";

        /// <summary>The worksheet listing the parishes of the diocese.</summary>
        public const string ParishesSheetName = "Parish List";

        /// <summary>The worksheet of instructions.</summary>
        public const string InstructionsSheetName = "Instructions";

        /// <summary>The date format of the date columns.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The Excel number format of the date columns.</summary>
        public const string DateNumberFormat = "yyyy-mm-dd";

        /// <summary>The first byte of a zip file (an .xlsx workbook is a zip).</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip file.</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>The OwnedBy text of a diocesan institution (kind 1).</summary>
        public const string OwnedByDiocese = "Diocese";

        /// <summary>The OwnedBy text of an Independent Catholic institution (kind 4).</summary>
        public const string OwnedByIndependent = "Independent Catholic";

        /// <summary>The headings of the Institutions worksheet, in column order (A to J).</summary>
        public static readonly IReadOnlyList<string> Headings =
        [
            "Name *", "Code", "Type *", "Owned By *", "Parish", "Established On", "Catholic Recognition On", "Admin First Name", "Admin Last Name", "Admin Email"
        ];

        /// <summary>The column widths of the Institutions worksheet.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [40, 12, 28, 22, 36, 16, 24, 20, 20, 32];

        /// <summary>The date columns of the Institutions worksheet (zero-based: Established On, Catholic Recognition On).</summary>
        public static readonly IReadOnlyList<int> DateColumns = [5, 6];
    }

    /// <summary>
    /// The owner kinds of an institution (dbo.Institution.SponsorKind, decision IN3). The diocese owns kinds 1 and 4 and reads kinds 2 and 3.
    /// </summary>
    public enum InstitutionSponsorKind: byte
    {
        /// <summary>Owned by the diocese (1).</summary>
        Diocese = 1,

        /// <summary>Owned by a parish (2).</summary>
        Parish = 2,

        /// <summary>Owned by a congregation present in the diocese (3).</summary>
        Congregation = 3,

        /// <summary>An independent institution recognised as Catholic by the diocese (4).</summary>
        IndependentCatholic = 4
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_Institution_Manage (the Result column of ActionIds 1, 2, 3, 8 and 9; a positive insert result is the new identifier).
    /// </summary>
    public enum InstitutionOutcome
    {
        /// <summary>Replace the Admin: the new Admin already holds that job role in the institution (-13, Institution.usp_Invitation_Manage action 3).</summary>
        AdminIsStaff = -13,

        /// <summary>Revoke: the staff row has no Institution portal account, or there is no current Admin with one (-12, Institution.usp_Invitation_Manage action 2).</summary>
        NoPortalAccess = -12,

        /// <summary>The congregation has no active presence in the diocese chosen (decision IN23, script 635).</summary>
        CongregationNotPresent = -11,

        /// <summary>A live institution of the diocese has the name (-99).</summary>
        NameExists = -99,

        /// <summary>An Admin e-mail was given without the Admin's first and last name (-10).</summary>
        AdminNameMissing = -10,

        /// <summary>Close: the institution is already closed; reopen: it is not closed (-9).</summary>
        CloseStateInvalid = -9,

        /// <summary>An Independent Catholic institution has no recognition date (-8).</summary>
        RecognitionMissing = -8,

        /// <summary>The dates are out of order (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The type is not an active institution type (-6).</summary>
        TypeInvalid = -6,

        /// <summary>The parish is not a live parish of the diocese (-5).</summary>
        ParishInvalid = -5,

        /// <summary>The institution has current staff other than its Admin and cannot be deleted (-4).</summary>
        HasStaff = -4,

        /// <summary>The diocese does not own the institution, or the owner kind is not 1 or 4 (-3).</summary>
        NotOwned = -3,

        /// <summary>No live institution of the diocese has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The write was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_InstitutionParish_Manage (ActionIds 1 to 3; a positive insert result is the new identifier).
    /// </summary>
    public enum InstitutionParishOutcome
    {
        /// <summary>An open link to the parish exists (-99).</summary>
        LinkExists = -99,

        /// <summary>The end date is before the start date (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The parish owns the institution, so it is not a supporting parish (-6).</summary>
        OwnerParish = -6,

        /// <summary>The parish is not a live parish of the diocese (-5).</summary>
        ParishInvalid = -5,

        /// <summary>The diocese does not own the institution (-3).</summary>
        NotOwned = -3,

        /// <summary>No live institution or link of the diocese has the identifier, or the link is already ended (0).</summary>
        NotFound = 0,

        /// <summary>The write was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The row findings of dbo.usp_InstitutionImport_Manage (ResultCode).
    /// </summary>
    public enum InstitutionImportCode
    {
        /// <summary>The name is used by a live institution of the diocese or by another row of the file (-99).</summary>
        NameExists = -99,

        /// <summary>Warning: a similar name exists in the diocese (-50).</summary>
        SimilarName = -50,

        /// <summary>An Admin e-mail without first and last name (-10).</summary>
        AdminNameMissing = -10,

        /// <summary>An Independent Catholic row has no recognition date (-8).</summary>
        RecognitionMissing = -8,

        /// <summary>The type name is not an active type (-6).</summary>
        TypeUnknown = -6,

        /// <summary>The parish name is not one live parish of the diocese (-5).</summary>
        ParishUnknown = -5,

        /// <summary>OwnedBy is not Diocese or Independent Catholic (-3).</summary>
        OwnerInvalid = -3
    }

    /// <summary>
    /// The severity of an import finding (dbo.usp_InstitutionImport_Manage, Severity).
    /// </summary>
    public enum InstitutionImportSeverity: byte
    {
        /// <summary>The row cannot be saved (1).</summary>
        Error = 1,

        /// <summary>The row is saved anyway (2).</summary>
        Warning = 2
    }

    /// <summary>
    /// The tabs of the Parish portal Institutions list (InstitutionQueryDTO.ParishRelation, @ParishRelation of dbo.usp_Institution_Manage action 5, script 699).
    /// </summary>
    public enum InstitutionParishRelation: byte
    {
        /// <summary>Owned by the parish or one of its missions (1).</summary>
        Owned = 1,

        /// <summary>Located in the parish or one of its missions (2).</summary>
        LocatedIn = 2,

        /// <summary>Supported by the parish or one of its missions through an open supporting-parish link (3).</summary>
        Supported = 3
    }
}
