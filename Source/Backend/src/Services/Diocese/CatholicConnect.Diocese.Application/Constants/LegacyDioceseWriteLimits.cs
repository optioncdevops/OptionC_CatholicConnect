namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Limits of the bodies of the legacy write calls that the Diocese API checks before it forwards them (School Group, File Library, Training and
    /// PD Certification Periods; Doc/Migration/OptionCDioceseApi/Inventory/D_directory_groups_dashboard.md section 4 and E_filelibrary_training_support.md
    /// sections 5, 13, 14 and 21). They equal the parameter and column sizes of the legacy procedures, which cut or fail silently; the frontend
    /// validators mirror them.
    /// </summary>
    public static class LegacyDioceseWriteLimits
    {
        /// <summary>Longest school group name (the @Name varchar(50) of Diocese.administration_insertSchoolGroup and _updateSchoolGroup).</summary>
        public const int SchoolGroupNameMaxLength = 50;

        /// <summary>Longest comma-joined id list the legacy save passes on (@Schools and @Members are varchar(8000)).</summary>
        public const int IdListMaxLength = 8000;

        /// <summary>Most digits of a legacy id (an int: 2,147,483,647 has 10 digits).</summary>
        public const int IdMaxDigits = 10;

        /// <summary>Most schools, and most members, of one school group: as many of the longest ids, each with its comma, as fit IdListMaxLength (727).</summary>
        public const int SchoolGroupIdsMaxCount = IdListMaxLength / (IdMaxDigits + 1);

        /// <summary>Longest file title (dbo.FileUploads title, varchar(50)).</summary>
        public const int FileTitleMaxLength = 50;

        /// <summary>Longest file description (the @FileDescription varchar(2000) of the legacy procedures).</summary>
        public const int FileDescriptionMaxLength = 2000;

        /// <summary>Longest stored file name: the legacy save stores the upload name without spaces in dbo.FileUploads.FilePath varchar(100).</summary>
        public const int FileNameMaxLength = 100;

        /// <summary>Largest file of the library, in bytes (5 MB, the rule of the File Library page).</summary>
        public const long FileMaxSizeBytes = 5L * 1024 * 1024;

        /// <summary>The file types the library accepts (extension without the dot, lower case), the same 13 as the frontend validator.</summary>
        public static readonly IReadOnlyCollection<string> FileExtensions = new HashSet<string>(["pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt", "csv", "jpg", "jpeg", "png", "gif"], StringComparer.OrdinalIgnoreCase);

        /// <summary>The Target Schools values the legacy details page offers: 1 All Schools, 2 Catholic Schools, 3 Religious Ed Schools.</summary>
        public static readonly IReadOnlyCollection<long> FileTargetSchools = [1, 2, 3];

        /// <summary>The Target Audience values the legacy details page offers: 2 Staff And Administrators, 9 Administrators, 4 Staff.</summary>
        public static readonly IReadOnlyCollection<long> FileTargetAudiences = [2, 4, 9];

        /// <summary>Longest training event name (PD.Events title, varchar(100)).</summary>
        public const int TrainingTitleMaxLength = 100;

        /// <summary>Smallest capacity of a training event.</summary>
        public const int TrainingCapacityMin = 1;

        /// <summary>Largest capacity of a training event (PD.Events capacity is a smallint; more ends in a SQL error).</summary>
        public const int TrainingCapacityMax = short.MaxValue;

        /// <summary>Longest instructor of a session (varchar(100)).</summary>
        public const int TrainingInstructorMaxLength = 100;

        /// <summary>Longest location of a session (varchar(100)).</summary>
        public const int TrainingLocationMaxLength = 100;

        /// <summary>Longest credit hours text of a session (the page's limit of 5 characters).</summary>
        public const int TrainingCreditHoursMaxLength = 5;

        /// <summary>Most decimals of the credit hours of a session (decimal(7,2)).</summary>
        public const int TrainingCreditHoursDecimals = 2;

        /// <summary>Largest credit hours of a session (decimal(7,2)).</summary>
        public const decimal TrainingCreditHoursMax = 99999.99m;

        /// <summary>Longest comma-joined user id list of one registration call (@UsersList varchar(1000), cut silently beyond).</summary>
        public const int TrainingUsersListMaxLength = 1000;

        /// <summary>Earliest year of a certification period.</summary>
        public const int CertificationYearMin = 1900;

        /// <summary>Latest year of a certification period.</summary>
        public const int CertificationYearMax = 9999;
    }
}
